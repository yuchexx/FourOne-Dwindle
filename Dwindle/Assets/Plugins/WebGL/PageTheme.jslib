// web builds: passes the game's colors to the page around it (FitWindow template, page.js)
mergeInto(LibraryManager.library, {
  DwindlePageTheme: function (json) {
    var text = UTF8ToString(json);
    try { if (window.Page && window.Page.setTheme) window.Page.setTheme(JSON.parse(text)); } catch (e) {}
  }
});
