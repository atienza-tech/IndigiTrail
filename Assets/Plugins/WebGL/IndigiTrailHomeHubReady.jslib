mergeInto(LibraryManager.library, {
  IndigiTrailNotifyHomeHubReady: function () {
    if (typeof window === "undefined") return;
    window.setTimeout(function () {
      window.dispatchEvent(new Event("indigi:homeHubReady"));
    }, 0);
  }
});
