"""Optional visual regression: python tests/preview.py [--browser PATH]."""
import argparse
from pathlib import Path
from playwright.sync_api import sync_playwright

cli = argparse.ArgumentParser()
cli.add_argument('--browser', help='path to a Chromium test executable')
cli.add_argument('--output', type=Path)
args = cli.parse_args()
root = Path(__file__).resolve().parents[1]
app = root
with sync_playwright() as pw:
    browser = pw.chromium.launch(executable_path=args.browser, headless=True)
    page = browser.new_page(viewport={'width': 1376, 'height': 816}, reduced_motion='no-preference')
    errors, network = [], []
    page.on('pageerror', lambda e: errors.append(str(e)))
    page.on('request', lambda r: network.append(r.url) if r.url.startswith(('https:', 'http:')) else None)
    page.goto((app/'web/preview.html').as_uri())
    page.wait_for_selector('body[data-ready=true]', timeout=20000)
    frames = 'preview.stage.frames'
    def wait_for_frames(above):
        for _ in range(80):
            if page.evaluate(frames) > above:
                return
            page.wait_for_timeout(100)
        raise AssertionError(('Frame timeout', errors))
    wait_for_frames(10)
    assert page.evaluate('preview.stage.gl.getError()') == 0
    assert page.locator('canvas').count() == 1
    page.wait_for_timeout(1300)
    assert page.evaluate("AstralName==='流萤 · 末光' && AstralRig.parts.length===54 && AstralGlass.wings.layers.length===7 && !!preview.stage.hour && !!preview.stage.wings")
    if args.output:
        page.screenshot(path=args.output)
    page.locator('[data-key=hourglass]').click()
    assert page.evaluate('!preview.prefs.hourglass')
    page.locator('[data-key=hourglass]').click()
    page.click('[data-act=focus]')
    assert page.evaluate('preview.prefs.mode') == 'focus'
    page.click('[data-act=gallery]')
    page.keyboard.press('Escape')
    assert page.evaluate('preview.prefs.mode') == 'focus'
    page.click('[data-act=companion]')
    page.select_option('[data-key=theme]', 'light')
    page.select_option('[data-key=fps]', '30')
    page.reload()
    page.wait_for_selector('body[data-ready=true]')
    assert page.evaluate('preview.prefs.fps===30 && preview.prefs.theme==="light"')
    page.click('[data-act=off]')
    page.wait_for_timeout(150)
    paused = page.evaluate(frames)
    page.wait_for_timeout(500)
    assert paused == page.evaluate(frames)
    page.click('[data-act=reset]')
    wait_for_frames(paused)
    page.emulate_media(reduced_motion='reduce')
    for _ in range(30):
        if page.evaluate('preview.stage.slow.matches && !preview.stage.scheduled'):
            break
        page.wait_for_timeout(100)
    state = page.evaluate('[preview.stage.slow.matches,preview.stage.scheduled]')
    assert state == [True, 0], (state, errors)
    paused = page.evaluate(frames)
    page.wait_for_timeout(350)
    assert paused == page.evaluate(frames)
    page.emulate_media(reduced_motion='no-preference')
    wait_for_frames(paused)
    assert not errors and not network, (errors, network)
    print('PASS WebGL, controls, preferences, pause/resume, reduced motion, no HTTP(S) requests')
    browser.close()
