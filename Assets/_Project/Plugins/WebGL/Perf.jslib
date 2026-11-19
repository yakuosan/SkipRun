// 性能の計測モード(DEV-01、02_design 6.75)。ブラウザから時間とメモリを読む
mergeInto(LibraryManager.library, {
  // ページの読み込み開始(navigation start)からのミリ秒
  PerfNowMs: function () {
    return performance.now();
  },
  // JS ヒープの使用量(MB)。performance.memory は Chrome だけなので、ほかでは -1
  PerfJsHeapMB: function () {
    return performance.memory ? performance.memory.usedJSHeapSize / 1048576 : -1;
  },
  // WebAssembly のメモリの大きさ(MB)
  PerfWasmMB: function () {
    return HEAPU8.length / 1048576;
  },
});
