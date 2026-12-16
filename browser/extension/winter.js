(() => {
  const host = document.createElement("che-winter");
  host.style.cssText = "position:fixed;inset:0;overflow:hidden;pointer-events:none;z-index:1000";
  const root = host.attachShadow({ mode: "closed" });
  const snow = document.createElement("div");
  const ice = document.createElement("che-winter-ice");
  const style = document.createElement("style");
  style.textContent = `
    i { position:absolute; top:-6px; border-radius:50%; background:white;
        animation:fall linear infinite }
    @keyframes fall { to { transform:translate(4vw,calc(100vh + 12px)) } }
    button { position:absolute; top:0; left:0; cursor:pointer; pointer-events:auto;
             padding:0; background:none; border:none; font:32px system-ui; white-space:nowrap }
    span { position:absolute; font:22px system-ui }
  `;
  root.append(style, snow);
  let options = winterDefaults;
  let flight, nextFlight, dropTimer, lastRoute, anchor;

  function clearIce() {
    ice.remove();
    anchor?.removeAttribute("data-che-winter-anchor");
    anchor = null;
  }

  function placeIce() {
    const input = document.querySelector("#prompt-textarea");
    const box = input?.closest('[data-testid="composer"], .group\\/composer, [data-type="unified-composer"]')
      ?? input?.closest("form");
    if (!box || box === input || box.getBoundingClientRect().width < 160) {
      clearIce();
      return;
    }
    if (anchor === box && ice.parentElement === box) return;
    clearIce();
    anchor = box;
    if (getComputedStyle(box).position === "static") box.dataset.cheWinterAnchor = "";
    box.append(ice);
  }

  const changes = new MutationObserver(() => {
    if (!ice.isConnected || !anchor?.querySelector("#prompt-textarea")) placeIce();
  });

  function snowfall() {
    const flakes = document.createDocumentFragment();
    const count = Math.round(options.density * (options.eco ? 0.36 : 1.2));
    for (let i = 0; i < count; i++) {
      const dot = document.createElement("i");
      const size = 1.5 + Math.random() * 3;
      const duration = (10 + Math.random() * 9) / (0.65 + options.speed / 65);
      Object.assign(dot.style, {
        left: Math.random() * 104 - 4 + "%",
        width: size + "px", height: size + "px",
        opacity: 0.25 + Math.random() * 0.55,
        animationDuration: duration + "s",
        animationDelay: -Math.random() * duration + "s"
      });
      flakes.append(dot);
    }
    snow.replaceChildren(flakes);
  }

  function drop() {
    if (!flight || root.querySelectorAll("span").length >= 12) return;
    const rect = flight.getBoundingClientRect();
    for (const offset of [-24, 0, 24]) {
      const gift = document.createElement("span");
      gift.textContent = "🎁";
      gift.style.left = rect.left + rect.width / 2 + offset + "px";
      gift.style.top = rect.bottom + "px";
      root.append(gift);
      gift.animate([{ transform: "none" }, { transform: "translateY(100vh) rotate(90deg)" }],
        { duration: 1200 + Math.random() * 800, easing: "ease-in" }).onfinish = () => gift.remove();
    }
  }

  function stop() {
    clearTimeout(nextFlight);
    clearTimeout(dropTimer);
    flight?.getAnimations().forEach(animation => animation.cancel());
    flight?.remove();
    flight = null;
    root.querySelectorAll("span").forEach(gift => gift.remove());
  }

  function fly() {
    if (!options.enabled || !options.sleigh || document.hidden) return;
    stop();
    const routes = [[75, 43, 8], [8, 41, 76], [48, 10, 48], [12, 65, 12], [24, 32, 19, 32, 20]];
    const choices = routes.filter((_, i) => i !== lastRoute);
    const path = choices[Math.floor(Math.random() * choices.length)];
    lastRoute = routes.indexOf(path);
    const left = Math.random() < 0.5;
    flight = document.createElement("button");
    flight.textContent = "🦌🦌🦌🛷🎅";
    flight.setAttribute("aria-label", "Hediye bırak");
    flight.onclick = drop;
    root.append(flight);
    const frames = path.map((y, index) => {
      const t = index / (path.length - 1);
      const x = left ? 1 - t : t;
      return { transform: `translate(calc(${x * 100}vw + ${(x - 1) * 100}%), ${y}vh) scaleX(${left ? 1 : -1})` };
    });
    dropTimer = setTimeout(drop, 3000);
    flight.animate(frames, 6000).onfinish = () => {
      stop();
      nextFlight = setTimeout(fly, 36000 + Math.random() * 48000);
    };
  }

  function render() {
    changes.disconnect();
    stop();
    clearIce();
    host.remove();
    if (!options.enabled || document.hidden) return;
    document.documentElement.append(host);
    snowfall();
    if (options.frost) {
      placeIce();
      changes.observe(document.body, { childList: true, subtree: true });
    }
    if (options.sleigh) nextFlight = setTimeout(fly, 8000);
  }

  chrome.runtime.onMessage.addListener(message => {
    if (message === "fly") fly();
  });
  async function load() {
    options = await chrome.storage.local.get(winterDefaults);
    render();
  }
  chrome.storage.local.onChanged.addListener(load);
  document.addEventListener("visibilitychange", render);
  load();
})();
