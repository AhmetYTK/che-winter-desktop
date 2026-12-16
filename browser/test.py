"""Load the unpacked extension on an offline, synthetic composer."""
import os
import tempfile
from pathlib import Path

from playwright.sync_api import sync_playwright

extension = Path(__file__).resolve().parent / "extension"
with tempfile.TemporaryDirectory() as profile, sync_playwright() as playwright:
    context = playwright.chromium.launch_persistent_context(
        profile,
        executable_path=os.getenv("CHROMIUM"),
        channel=os.getenv("BROWSER", "chromium"),
        headless=True,
        ignore_default_args=["--disable-extensions"],
        args=["--enable-unsafe-extension-debugging"],
    )
    try:
        page = context.pages[0]
        session = context.browser.new_browser_cdp_session()
        print(context.browser.version)
        extension_id = session.send("Extensions.loadUnpacked", {"path": str(extension)})["id"]
        popup = context.new_page()
        popup.goto(f"chrome-extension://{extension_id}/popup.html")
        popup.locator("#enabled").wait_for()
        popup.wait_for_function("document.querySelector('#enabled').checked")
        page.bring_to_front()
        page.on("pageerror", lambda error: print(error))
        page.route("**/*", lambda route: route.fulfill(
            content_type="text/html",
            body="""<form><div class="group/composer" style="width:600px;border-radius:22px">
                <textarea id="prompt-textarea"></textarea></div></form>""",
        ))
        page.goto("https://chatgpt.com/")
        ice = page.locator("che-winter-ice")
        box = page.locator(".group\\/composer")
        ice.wait_for(timeout=10000)
        assert page.locator("che-winter").count() == 1
        for height in (72, 212, 81):
            box.evaluate("(element, h) => element.style.height = h + 'px'", height)
            assert ice.bounding_box() == box.bounding_box()
            assert ice.evaluate("el => getComputedStyle(el).pointerEvents") == "none"
        page.locator("textarea").click()
        assert page.locator("textarea").evaluate("el => document.activeElement === el")
        page.locator("form").evaluate("el => el.remove()")
        ice.wait_for(state="detached")
        page.evaluate("""document.body.innerHTML =
            '<form style="height:80px"><textarea id="prompt-textarea"></textarea></form>'""")
        ice.wait_for()
        assert ice.count() == 1
        popup.evaluate("chrome.storage.local.set({enabled: false})")
        ice.wait_for(state="detached")
        assert page.locator("che-winter").count() == 0
        popup.evaluate("chrome.storage.local.set({enabled: true})")
        ice.wait_for()
        page.goto("https://example.org/")
        assert page.locator("che-winter, che-winter-ice").count() == 0
        print("Extension scope, frost resizing, click-through and reattachment passed")
    finally:
        context.close()
