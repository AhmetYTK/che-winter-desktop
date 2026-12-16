const fly = document.querySelector("#fly");

function updateButton() {
  fly.disabled = !document.querySelector("#enabled").checked ||
    !document.querySelector("#sleigh").checked;
}

chrome.storage.local.get(winterDefaults).then(settings => {
  for (const [name, value] of Object.entries(settings)) {
    const input = document.getElementById(name);
    const checkbox = input.type === "checkbox";
    if (checkbox) input.checked = value;
    else input.value = value;

    input.onchange = () => {
      chrome.storage.local.set({ [name]: checkbox ? input.checked : input.valueAsNumber });
      updateButton();
    };
  }
  updateButton();
});

fly.onclick = async () => {
  const [tab] = await chrome.tabs.query({ active: true, currentWindow: true });
  try {
    await chrome.tabs.sendMessage(tab.id, "fly");
    window.close();
  } catch {
    document.querySelector("footer").textContent = "ChatGPT sekmesini açıp sayfayı yenile.";
  }
};
