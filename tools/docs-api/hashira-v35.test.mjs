// Rules for adopting hashira v3.5.0, which v3 now points at:
// - hashira's docs theme wraps long sidebar names itself, so .github/docs-sidebar.css and
//   pages.json's theme_css are gone, and nothing in the repo points at them any more;
// - publish.yml's site-check builds with pages-build.yml (contents: read only, no deploy input,
//   the default artifact name, kept 7 days), and its comment says how to recover a late approval
//   with a hand run of site.yml with `source: latest-release`;
// - site.yml takes a `source` choice (main or latest-release) on a hand run only, and passes it to
//   pages-site.yml with a 'main' fallback for the release path; released and prebuilt are as before;
// - the repo's conventions hold: every hashira ref at @v3, the same pre-build command in ci.yml,
//   publish.yml and site.yml, no github.workflow_ref guard, no coverage_artifact_name, and
//   ci.yml's docs job as it is on main apart from its SDK, which follows site.yml's.
//
// The workflows are read as text, by indentation, and also parsed with PyYAML when python3 has
// it. hashira's `cli.js --check` runs from HASHIRA_DIR when set, else a clone of the v3 tag.
import { test, describe, after } from 'node:test'
import assert from 'node:assert/strict'
import { spawnSync } from 'node:child_process'
import { existsSync, mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join, relative, resolve, sep } from 'node:path'

const root = resolve(import.meta.dirname, '..', '..')
const THIS_FILE = relative(root, import.meta.filename).split(sep).join('/')
const SITE_YML = '.github/workflows/site.yml'
const CI_YML = '.github/workflows/ci.yml'
const PUBLISH_YML = '.github/workflows/publish.yml'
const PAGES_JSON = '.github/pages.json'
const SIDEBAR_CSS = ['.github/docs', 'sidebar.css'].join('-')
const PAGES_SITE = 'skathio/hashira/.github/workflows/pages-site.yml@v3'
const PAGES_BUILD = 'skathio/hashira/.github/workflows/pages-build.yml@v3'
const PRE_BUILD = 'bash tools/docs-api/pre-build.sh'
const WORKFLOWS = [CI_YML, PUBLISH_YML, SITE_YML]

const read = (rel) => readFileSync(join(root, rel), 'utf8')
const linesOf = (rel) => read(rel).split('\n')

// ---------------------------------------------------------------- hashira checkout

let cloned = null
function hashiraDir() {
  if (process.env.HASHIRA_DIR) {
    return resolve(process.env.HASHIRA_DIR)
  }
  if (!cloned) {
    cloned = mkdtempSync(join(tmpdir(), 'rogue-hashira-'))
    const run = spawnSync('git', ['clone', '--quiet', '--depth', '1', '--branch', 'v3',
      'https://github.com/skathio/hashira.git', cloned], { encoding: 'utf8' })
    assert.equal(run.status, 0, `cloning hashira v3 failed: ${run.stderr}`)
  }
  return cloned
}
after(() => cloned && rmSync(cloned, { recursive: true, force: true }))

// ---------------------------------------------------------------- YAML by indentation

const indentOf = (line) => line.match(/^ */)[0].length
const isBlank = (line) => line.trim() === '' || line.trim().startsWith('#')

function blockAt(lines, start) {
  const depth = indentOf(lines[start]) + (lines[start].trimStart().startsWith('- ') ? 1 : 0)
  const end = lines.findIndex((l, i) => i > start && !isBlank(l) && indentOf(l) <= depth)
  return lines.slice(start, end < 0 ? lines.length : end)
}

function keyBlock(lines, key, indent = null) {
  const at = lines.findIndex((l) => {
    const m = l.match(/^( *)(?:- )?([A-Za-z0-9_-]+):(?:\s|$)/)
    return m && m[2] === key && (indent === null || m[1].length === indent)
  })
  return at < 0 ? null : blockAt(lines, at)
}

function scalar(block) {
  if (!block) {
    return undefined
  }
  const raw = block[0].replace(/^\s*(?:- )?[A-Za-z0-9_-]+:\s*/, '')
  const quoted = raw.match(/^(['"])(.*)\1\s*(?:#.*)?$/)
  return quoted ? quoted[2] : raw.replace(/\s+#.*$/, '').trim()
}

// A list value, written either `[a, b]` or as `- a` lines under the key.
function listOf(block) {
  if (!block) {
    return undefined
  }
  const flow = scalar(block).match(/^\[(.*)\]$/)
  const items = flow ? flow[1].split(',') : block.slice(1).filter((l) => !isBlank(l)).map((l) => l.replace(/^\s*-\s*/, ''))
  return items.map((s) => s.replace(/\s+#.*$/, '').trim().replace(/^(['"])(.*)\1$/, '$2')).filter(Boolean)
}

function jobs(file) {
  const lines = linesOf(file)
  const start = lines.findIndex((l) => /^jobs:\s*$/.test(l))
  assert.ok(start >= 0, `${file} has no top-level jobs: key`)
  const out = {}
  blockAt(lines, start).forEach((line, i) => {
    const head = line.match(/^ {2}([A-Za-z0-9_-]+):/)
    if (head) {
      out[head[1]] = blockAt(lines, start + i)
    }
  })
  return out
}

const withValue = (job, key) => scalar(keyBlock(keyBlock(job, 'with', 4) ?? [], key))
const jobUses = (job) => scalar(keyBlock(job, 'uses', 4))

function permissionsOf(job) {
  const block = keyBlock(job, 'permissions', 4)
  assert.ok(block, 'the job declares no permissions')
  if (/:\s*\{\s*\}/.test(block[0])) {
    return {}
  }
  return Object.fromEntries(block.slice(1).filter((l) => !isBlank(l))
    .map((l) => l.replace(/\s+#.*$/, '').trim().split(/:\s*/)))
}

// The `#` lines right above a line of the file that matches `re`.
function commentAbove(file, re) {
  const lines = linesOf(file)
  const at = lines.findIndex((l) => re.test(l))
  assert.ok(at >= 0, `${file} has no line matching ${re}`)
  let start = at
  while (start > 0 && lines[start - 1].trim().startsWith('#')) {
    start--
  }
  return lines.slice(start, at).map((l) => l.replace(/^\s*#\s?/, '')).join(' ').replace(/\s+/g, ' ')
}

const siteCheck = () => {
  const job = jobs(PUBLISH_YML)['site-check']
  assert.ok(job, 'publish.yml has no site-check job')
  return job
}

const siteCaller = () => {
  const found = Object.values(jobs(SITE_YML)).filter((job) => jobUses(job) === PAGES_SITE)
  assert.equal(found.length, 1, `site.yml must have one job with uses: ${PAGES_SITE}`)
  return found[0]
}

function triggerInputs(trigger) {
  const on = keyBlock(linesOf(SITE_YML), 'on', 0)
  assert.ok(on, 'site.yml has no on: key')
  const block = keyBlock(on, trigger, 2)
  assert.ok(block, `site.yml has no ${trigger} trigger`)
  return keyBlock(block, 'inputs', 4) ?? []
}

const sourceInput = () => {
  const block = keyBlock(triggerInputs('workflow_dispatch'), 'source', 6)
  assert.ok(block, 'site.yml workflow_dispatch has no source input')
  return block
}

// ---------------------------------------------------------------- the sidebar CSS

describe('hashira\'s theme wraps the sidebar, so rogue\'s own sidebar CSS is gone', () => {
  test(`${SIDEBAR_CSS} is removed`, () => {
    assert.ok(!existsSync(join(root, SIDEBAR_CSS)), `${SIDEBAR_CSS} still exists`)
  })

  test('pages.json has no theme_css key', () => {
    assert.ok(!('theme_css' in JSON.parse(read(PAGES_JSON))), 'pages.json still sets theme_css')
  })

  test('no tracked file but the changelog names the sidebar CSS any more', () => {
    const run = spawnSync('git', ['grep', '-l', '-F', SIDEBAR_CSS.split('/').pop(), '--', '.',
      ':!CHANGELOG.md', `:!${THIS_FILE}`], { cwd: root, encoding: 'utf8' })
    assert.equal(run.stdout.trim(), '', `still named in: ${run.stdout.trim()}`)
  })

  test('CLAUDE.md no longer mentions theme_css', () => {
    assert.ok(!read('CLAUDE.md').includes('theme_css'), 'CLAUDE.md still mentions theme_css')
  })

  test('hashira\'s cli.js --check passes on pages.json and docs/', { timeout: 2 * 60 * 1000 }, () => {
    const cli = join(hashiraDir(), '.github/actions/docs-build/lib/cli.js')
    const run = spawnSync(process.execPath, [cli, '--check'], { cwd: root, encoding: 'utf8' })
    assert.equal(run.status, 0, `cli.js --check failed:\n${run.stdout}${run.stderr}`)
  })
})

// ---------------------------------------------------------------- publish.yml site-check

describe('publish.yml\'s site-check builds with pages-build.yml', () => {
  test('it calls pages-build.yml at the moving v3 tag, with the moving-tag comment', () => {
    const job = siteCheck()
    assert.equal(jobUses(job), PAGES_BUILD)
    assert.match(keyBlock(job, 'uses', 4)[0], /#\s*moving major tag/)
  })

  test('it is granted contents: read and nothing else', () => {
    assert.deepEqual(permissionsOf(siteCheck()), { contents: 'read' })
  })

  test('it passes no deploy input', () => {
    assert.equal(withValue(siteCheck(), 'deploy'), undefined)
  })

  test('it keeps .NET 11.0.x and the pre-build command', () => {
    assert.equal(withValue(siteCheck(), 'dotnet_version'), '11.0.x')
    assert.equal(withValue(siteCheck(), 'docs_pre_build_command'), PRE_BUILD)
  })

  test('it keeps the default artifact name, the one site.yml deploys', () => {
    const name = withValue(siteCheck(), 'artifact_name')
    assert.ok(name === undefined || name === 'github-pages', `artifact_name is ${name}`)
    assert.equal(withValue(siteCaller(), 'artifact_name'), 'github-pages')
  })

  test('it keeps the artifact 7 days', () => {
    assert.equal(withValue(siteCheck(), 'artifact_retention_days'), '7')
  })

  test('the comment above it gives the 7 days, contents: read and the latest-release recovery', () => {
    const comment = commentAbove(PUBLISH_YML, /^ {2}site-check:/)
    assert.match(comment, /contents: read/)
    assert.match(comment, /\b(?:7|seven) days?\b/)
    assert.doesNotMatch(comment, /\b(?:one|1) day\b/)
    assert.match(comment, /site\.yml/)
    assert.match(comment, /latest-release/)
    assert.match(comment, /production/)
    assert.match(comment, /\btag\b/)
  })
})

// ---------------------------------------------------------------- site.yml source

describe('site.yml takes a source on a hand run and falls back to main', () => {
  test('workflow_dispatch has a source choice of exactly main and latest-release, default main', () => {
    const block = sourceInput()
    assert.equal(scalar(keyBlock(block, 'type')), 'choice')
    assert.deepEqual(listOf(keyBlock(block, 'options')), ['main', 'latest-release'])
    assert.equal(scalar(keyBlock(block, 'default')), 'main')
  })

  test('its description tells the operator when to use latest-release', () => {
    const description = scalar(keyBlock(sourceInput(), 'description')) ?? ''
    assert.match(description, /latest-release/)
    assert.match(description, /tag/)
  })

  test('workflow_call has no source input', () => {
    assert.equal(keyBlock(triggerInputs('workflow_call'), 'source', 6), null)
  })

  test('the pages-site.yml call passes source with a main fallback', () => {
    assert.match(withValue(siteCaller(), 'source') ?? '', /^\$\{\{\s*inputs\.source\s*\|\|\s*'main'\s*\}\}$/)
  })

  test('released and prebuilt are passed as before', () => {
    const job = siteCaller()
    assert.match(withValue(job, 'released') ?? '', /^\$\{\{\s*inputs\.released\s*\}\}$/)
    assert.match(withValue(job, 'prebuilt') ?? '', /^\$\{\{\s*inputs\.released\s*\}\}$/)
    for (const trigger of ['workflow_dispatch', 'workflow_call']) {
      const released = keyBlock(triggerInputs(trigger), 'released', 6)
      assert.equal(scalar(keyBlock(released, 'type')), 'boolean', `${trigger} released type`)
      assert.equal(scalar(keyBlock(released, 'default')), 'false', `${trigger} released default`)
    }
  })

  test('the header names pages-build.yml and the latest-release recovery', () => {
    const lines = linesOf(SITE_YML)
    const header = lines.slice(0, lines.findIndex((l) => !l.startsWith('#'))).join(' ')
    assert.match(header, /pages-build\.yml/)
    assert.match(header, /latest-release/)
  })
})

// ---------------------------------------------------------------- the docs

describe('the docs describe the new release build', () => {
  for (const file of ['CLAUDE.md', '.claude/skills/release-prep/SKILL.md']) {
    test(`${file} no longer says the site is kept for one day`, () => {
      assert.doesNotMatch(read(file).replace(/\s+/g, ' '), /kept for (?:one|1) day/)
    })

    test(`${file} gives the latest-release recovery`, () => {
      assert.match(read(file), /latest-release/)
    })
  }

  test('CLAUDE.md says site-check builds with pages-build.yml, not a deploy: false call', () => {
    const text = read('CLAUDE.md').replace(/\s+/g, ' ')
    assert.match(text, /pages-build\.yml/)
    assert.doesNotMatch(text, /pages-site\.yml`? with `?deploy: false/)
  })
})

// ---------------------------------------------------------------- conventions

describe('the workflows keep the repo conventions', () => {
  test('every skathio/hashira ref is the moving v3 tag', () => {
    for (const file of WORKFLOWS) {
      const lines = linesOf(file).filter((l) => !isBlank(l))
      for (const line of lines.filter((l) => /uses:\s*skathio\/hashira\//.test(l))) {
        assert.match(line, /uses:\s*skathio\/hashira\/[^\s@]+@v3(?:\s|$)/, `${file}: ${line.trim()}`)
      }
      lines.forEach((line, i) => {
        if (/repository:\s*skathio\/hashira\s*(?:#.*)?$/.test(line)) {
          const ref = scalar(keyBlock(blockAt(lines, i - 1), 'ref'))
          assert.equal(ref, 'v3', `${file}: a hashira checkout is on ${ref}`)
        }
      })
      assert.ok(!lines.some((l) => /\blibrary_ref\s*:/.test(l)), `${file} passes library_ref`)
    }
  })

  test('ci.yml, publish.yml and site.yml pass the same pre-build command', () => {
    const docsJob = jobs(CI_YML).docs
    assert.ok(docsJob, 'ci.yml has no docs job')
    const ci = scalar(keyBlock(docsJob, 'pre_build_command'))
    assert.equal(ci, PRE_BUILD)
    assert.equal(withValue(siteCheck(), 'docs_pre_build_command'), ci)
    assert.equal(withValue(siteCaller(), 'docs_pre_build_command'), ci)
  })

  test('no workflow_ref guard and no coverage_artifact_name in publish.yml or site.yml', () => {
    for (const file of [PUBLISH_YML, SITE_YML]) {
      const live = linesOf(file).filter((l) => !isBlank(l)).map((l) => l.replace(/\s+#.*$/, ''))
      assert.ok(!live.some((l) => /github\.workflow_ref/.test(l)), `${file} checks github.workflow_ref`)
      assert.ok(!live.some((l) => /coverage_artifact_name/.test(l)), `${file} passes coverage_artifact_name`)
    }
  })

  test('site.yml keeps deny-all permissions at the top', () => {
    assert.ok(linesOf(SITE_YML).some((l) => /^permissions:\s*\{\s*\}\s*$/.test(l)), 'site.yml has no top-level permissions: {}')
  })

  // The .NET SDK line is the one part allowed to differ: it follows site.yml's dotnet_version, so the
  // docs job builds with the SDK the deploy uses.
  const sdkLine = /^(\s*dotnet-version:\s*).*$/
  const withoutSdk = (block) => block.map((l) => l.replace(sdkLine, '$1<sdk>'))

  test('ci.yml\'s docs job is as it is on main, apart from its SDK', (t) => {
    const show = spawnSync('git', ['show', `main:${CI_YML}`], { cwd: root, encoding: 'utf8' })
    if (show.status !== 0) {
      t.skip('no local main branch to compare with (a shallow checkout)')
      return
    }
    const lines = show.stdout.split('\n')
    const start = lines.findIndex((l) => /^ {2}docs:/.test(l))
    assert.ok(start >= 0, 'main\'s ci.yml has no docs job')
    assert.deepEqual(withoutSdk(jobs(CI_YML).docs), withoutSdk(blockAt(lines, start)))
  })

  test('ci.yml\'s docs job installs the SDK site.yml builds the docs with', () => {
    const sdk = jobs(CI_YML).docs.map((l) => l.match(/^\s*dotnet-version:\s*'?([^'\s]+)'?\s*$/)).find(Boolean)
    assert.ok(sdk, 'ci.yml\'s docs job sets no dotnet-version')
    assert.equal(sdk[1], withValue(siteCaller(), 'dotnet_version'))
  })

  test('the three workflows parse as YAML', (t) => {
    const probe = spawnSync('python3', ['-I', '-c', 'import yaml'], { encoding: 'utf8' })
    if (probe.status !== 0) {
      t.skip('python3 with PyYAML is not available')
      return
    }
    for (const file of WORKFLOWS) {
      const run = spawnSync('python3', ['-I', '-c', 'import sys, yaml; yaml.safe_load(open(sys.argv[1]))', join(root, file)],
        { encoding: 'utf8' })
      assert.equal(run.status, 0, `${file} does not parse:\n${run.stderr}`)
    }
  })
})
