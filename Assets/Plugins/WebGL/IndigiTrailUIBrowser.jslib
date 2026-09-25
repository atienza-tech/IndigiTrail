mergeInto(LibraryManager.library, {
  IndigiTrail_QuitToUrl: function (urlPointer) {
    var url = UTF8ToString(urlPointer);
    if (url && url.length > 0) window.location.assign(url);
  }
});
