// YouTube Playables の SDK(YT-01〜11、02_design 6.77)。
// SDK を呼ぶのはテンプレート(index.html)で、結果は window.flipRunPlatform にある。ここはそれを読み、
// gameReady / saveData / sendScore を呼ぶ。Playables の外では window.flipRunPlatform がないので何もしない
mergeInto(LibraryManager.library, {
  PfInPlayables: function () {
    var p = window.flipRunPlatform;
    return p && p.inPlayables ? 1 : 0;
  },
  PfLanguage: function () {
    var p = window.flipRunPlatform;
    var text = (p && p.language) || "";
    var size = lengthBytesUTF8(text) + 1;
    var buffer = _malloc(size);
    stringToUTF8(text, buffer, size);
    return buffer;
  },
  PfAudioEnabled: function () {
    var p = window.flipRunPlatform;
    return !p || p.audioEnabled ? 1 : 0;
  },
  PfPaused: function () {
    var p = window.flipRunPlatform;
    return p && p.paused ? 1 : 0;
  },
  // 0 = 読み込み中、1 = 読み込めた、2 = 失敗した
  PfLoadState: function () {
    var p = window.flipRunPlatform;
    return p ? p.loadState : 1;
  },
  PfLoadedData: function () {
    var p = window.flipRunPlatform;
    var text = (p && p.loadedData) || "";
    var size = lengthBytesUTF8(text) + 1;
    var buffer = _malloc(size);
    stringToUTF8(text, buffer, size);
    return buffer;
  },
  PfGameReady: function () {
    if (window.flipRunPlatform && window.flipRunPlatform.inPlayables) ytgame.game.gameReady();
  },
  PfSaveData: function (data) {
    if (!window.flipRunPlatform || !window.flipRunPlatform.inPlayables) return;
    ytgame.game.saveData(UTF8ToString(data)).catch(function (e) {
      console.warn("[Platform] saveData に失敗した", e && e.errorType);
    });
  },
  PfSendScore: function (score) {
    if (!window.flipRunPlatform || !window.flipRunPlatform.inPlayables) return;
    ytgame.engagement.sendScore({ value: score }).catch(function (e) {
      console.warn("[Platform] sendScore に失敗した", e && e.errorType);
    });
  },
});
