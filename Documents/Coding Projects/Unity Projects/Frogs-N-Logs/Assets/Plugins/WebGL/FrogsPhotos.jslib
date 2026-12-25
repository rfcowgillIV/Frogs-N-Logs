// Photo mode on the web (Dec 2026, PhotoAlbum.cs): saving and sharing pictures.
mergeInto(LibraryManager.library, {
  // On a phone or tablet the share sheet can save a picture to Photos or send it to somebody;
  // on a computer a plain download is what people expect.
  FrogsPhotoCanShare: function () {
    try {
      if (!navigator.canShare || !window.matchMedia("(pointer: coarse)").matches) return 0;
      var test = new File([new Uint8Array(1)], "frog.jpg", { type: "image/jpeg" });
      return navigator.canShare({ files: [test] }) ? 1 : 0;
    } catch (e) {}
    return 0;
  },

  // 1: the share sheet opened. 0: it's in the downloads.
  FrogsPhotoSave: function (namePtr, bytesPtr, length) {
    var name = UTF8ToString(namePtr);
    var bytes = new Uint8Array(length);
    bytes.set(HEAPU8.subarray(bytesPtr, bytesPtr + length));
    var download = function () {
      var url = URL.createObjectURL(new Blob([bytes], { type: "image/jpeg" }));
      var a = document.createElement("a");
      a.href = url;
      a.download = name;
      document.body.appendChild(a);
      a.click();
      a.remove();
      setTimeout(function () { URL.revokeObjectURL(url); }, 30000);
    };
    try {
      if (navigator.canShare && window.matchMedia("(pointer: coarse)").matches) {
        var file = new File([bytes], name, { type: "image/jpeg" });
        if (navigator.canShare({ files: [file] })) {
          navigator.share({ files: [file] }).catch(function (e) {
            if (!e || e.name !== "AbortError") download(); // (AbortError: they changed their mind)
          });
          return 1;
        }
      }
    } catch (e) {}
    download();
    return 0;
  },

  // Write the album through to the browser's own storage, so it's still there tomorrow.
  FrogsFilesFlush: function () {
    try { FS.syncfs(false, function () {}); } catch (e) {}
  }
});
