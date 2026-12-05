// Browser WebSocket for the WebGL build (System.Net.WebSockets doesn't exist there).
// One socket, auto-reconnect, inbound frames queued until C# polls them once per frame.
mergeInto(LibraryManager.library, {
  UpdraftSocketOpen: function (urlPtr) {
    var url = UTF8ToString(urlPtr);
    var s = window.__updraft = window.__updraft || { inbox: [], ws: null, url: url };
    s.url = url;
    function connect() {
      var ws = new WebSocket(s.url);
      s.ws = ws;
      ws.onmessage = function (e) { if (s.inbox.length < 2000) s.inbox.push(e.data); };
      ws.onclose = function () { if (s.ws === ws) setTimeout(connect, 2000); };
    }
    connect();
  },

  UpdraftSocketConnected: function () {
    var s = window.__updraft;
    return s && s.ws && s.ws.readyState === 1 ? 1 : 0;
  },

  UpdraftSocketSend: function (msgPtr) {
    var s = window.__updraft;
    if (s && s.ws && s.ws.readyState === 1) s.ws.send(UTF8ToString(msgPtr));
  },

  // Returns the next queued frame, or null when the queue is empty.
  UpdraftSocketRecv: function () {
    var s = window.__updraft;
    if (!s || s.inbox.length === 0) return null;
    var str = s.inbox.shift();
    var size = lengthBytesUTF8(str) + 1;
    var buf = _malloc(size);
    stringToUTF8(str, buf, size);
    return buf;
  }
});
