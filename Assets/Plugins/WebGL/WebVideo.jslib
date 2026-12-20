mergeInto(LibraryManager.library, {
  OpenRoomWebVideo: function (receiverPtr, videoIdPtr) {
    var receiver = UTF8ToString(receiverPtr);
    var videoId = UTF8ToString(videoIdPtr);
    if (window.parent === window) {
      window.dedUnityInstance.SendMessage(receiver, 'OnWebVideoClosed');
      return;
    }
    var onMessage = function (event) {
      if (event.origin !== window.location.origin || event.source !== window.parent ||
          event.data !== 'ded-cartoons-video-closed') return;
      window.removeEventListener('message', onMessage);
      window.dedUnityInstance.SendMessage(receiver, 'OnWebVideoClosed');
    };
    window.addEventListener('message', onMessage);
    window.parent.postMessage({ type: 'ded-cartoons-open-video', video: videoId }, window.location.origin);
  }
});
