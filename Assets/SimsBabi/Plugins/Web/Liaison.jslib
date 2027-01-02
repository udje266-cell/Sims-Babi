// La liaison du navigateur avec le serveur. Voir WebWire.cs.
mergeInto(LibraryManager.library, {
  $BabiWire: { socket: null, packets: [], state: 0 },

  BabiWireOpen__deps: ['$BabiWire'],
  BabiWireOpen: function (address) {
    var wire = { socket: null };
    BabiWire.packets = [];
    BabiWire.state = 0;
    try { wire.socket = new WebSocket(UTF8ToString(address)); }
    catch (error) { BabiWire.state = 2; return; }
    BabiWire.socket = wire.socket;
    wire.socket.binaryType = 'arraybuffer';
    // Une ancienne liaison qui répond en retard ne compte plus.
    wire.socket.onopen = function () { if (BabiWire.socket === wire.socket) BabiWire.state = 1; };
    wire.socket.onclose = function () { if (BabiWire.socket === wire.socket) BabiWire.state = 2; };
    wire.socket.onmessage = function (event) {
      if (BabiWire.socket === wire.socket) BabiWire.packets.push(new Uint8Array(event.data));
    };
  },

  BabiWireState__deps: ['$BabiWire'],
  BabiWireState: function () { return BabiWire.state; },

  BabiWireSend__deps: ['$BabiWire'],
  BabiWireSend: function (data, length) {
    if (BabiWire.state === 1) BabiWire.socket.send(HEAPU8.slice(data, data + length));
  },

  BabiWireNext__deps: ['$BabiWire'],
  BabiWireNext: function () { return BabiWire.packets.length > 0 ? BabiWire.packets[0].length : -1; },

  BabiWireTake__deps: ['$BabiWire'],
  BabiWireTake: function (data) { HEAPU8.set(BabiWire.packets.shift(), data); },

  BabiWireClose__deps: ['$BabiWire'],
  BabiWireClose: function () {
    var socket = BabiWire.socket;
    BabiWire.socket = null;
    BabiWire.packets = [];
    BabiWire.state = 2;
    if (socket) socket.close();
  },

  // Ce qui doit survivre au passage chez Google. index.html y range aussi le code de retour, et dans babiKept si le navigateur refuse.
  BabiKeep: function (key, text) {
    var name = UTF8ToString(key), kept = UTF8ToString(text);
    if (!window.babiKept) window.babiKept = {};
    window.babiKept[name] = kept;
    try { if (kept) localStorage.setItem(name, kept); else localStorage.removeItem(name); } catch (error) { }
  },

  BabiKept: function (key) {
    var name = UTF8ToString(key), kept = window.babiKept && window.babiKept[name];
    if (kept === undefined) { try { kept = localStorage.getItem(name); } catch (error) { } }
    kept = kept || '';
    var size = lengthBytesUTF8(kept) + 1, buffer = _malloc(size);
    stringToUTF8(kept, buffer, size);
    return buffer;
  },

  // Le micro et l'appareil : voir index.html.
  BabiMicAsk: function () { window.babiMic.ask(); },
  BabiMicState: function () { return window.babiMic.state; },
  BabiMicOpen: function (isOpen) { window.babiMic.open(isOpen !== 0); },
  BabiIsDesk: function () { return window.babiIsDesk ? 1 : 0; },
  BabiIsSpare: function () { return window.babiIsSpare ? 1 : 0; },

  // La mémoire de l'appareil en Go, ou 0 quand le navigateur ne la dit pas (iPhone, Firefox).
  BabiMemory: function () { return Math.round(navigator.deviceMemory || 0); },

  // PlayerPrefs se range dans IndexedDB : on attend que ce soit écrit avant de quitter la page.
  BabiLeave: function (address) {
    var target = UTF8ToString(address), isGone = false;
    function go() {
      if (isGone) return;
      isGone = true;
      window.location.assign(target);
    }
    setTimeout(go, 1500);
    try { FS.syncfs(false, go); } catch (error) { go(); }
  }
});
