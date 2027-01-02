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

  // Le kit de la voix (16.12.1) se coupe lui-même du jeu dans un navigateur : en quittant un salon, il oublie à qui répondre, et après une coupure
  // il croit être encore connecté. Le premier salon marchait, puis plus rien. À appeler avant la première connexion.
  BabiVoiceMend__deps: ['$Vivox'],
  BabiVoiceMend: function () {
    if (Vivox.isMended) return;
    Vivox.isMended = true;
    // Le kit vient de demander le micro : le lui redemander tout de suite couperait, sur iPhone, celui qui arrive.
    Vivox.micAskedAt = Date.now();
    Vivox.onSessionTerminated = function (session) {
      // Un ancien salon qui finit de se fermer ne dit rien du nouveau.
      if (Vivox.channelSession && Vivox.channelSession !== session) return;
      var calls = Vivox.callbacks.channelSessionCallbacks;
      Vivox.channelSession = null;
      if (calls && calls.onSessionTerminated) Vivox.callbackInteger(calls.onSessionTerminated, false);
    };
    Vivox.onDisconnected = function (session) {
      if (Vivox.loginSession && Vivox.loginSession !== session) return;
      var calls = Vivox.callbacks.loginSessionCallbacks;
      Vivox.channelSession = null;
      Vivox.loginSession = undefined;
      Vivox.voiceMeter.disable();
      if (calls && calls.onDisconnected) Vivox.callbackInteger(calls.onDisconnected, false);
    };
    // Quitter un salon où l'on n'était pas encore entré levait une erreur, et le salon restait.
    var room = Vivox5.ChannelSession.prototype, leave = room.disconnect;
    room.disconnect = function () {
      if (this.isEstablished) return leave.call(this);
      this.onChannelSessionTerminatedInternal();
      return true;
    };
  },

  // Le micro que prend le kit : sans lui, on n'entre dans aucun salon. Un téléphone le coupe parfois, après un vrai appel par exemple : on le redemande.
  BabiVoiceHasMic__deps: ['$Vivox'],
  BabiVoiceHasMic: function () {
    var stream = Vivox.streamLocal;
    if (stream && stream.getAudioTracks().some(function (track) { return track.readyState === 'live'; })) return 1;
    if (stream) { Vivox.streamLocal = null; Vivox.voiceMeter.disable(); Vivox.micAskedAt = 0; }
    if (Date.now() - Vivox.micAskedAt > 4000) { Vivox.micAskedAt = Date.now(); Vivox.initUserMedia(); }
    return 0;
  },

  // Le kit n'a pas répondu : le jeu et la page se remettent d'accord, hors du salon, ou déconnectés.
  BabiVoiceDrop__deps: ['$Vivox'],
  BabiVoiceDrop: function (isLogin) {
    var room = Vivox.channelSession, login = Vivox.loginSession, rooms = Vivox.callbacks.channelSessionCallbacks, logins = Vivox.callbacks.loginSessionCallbacks;
    Vivox.channelSession = null;
    try { if (room) room.disconnect(); } catch (error) { }
    if (rooms && rooms.onSessionTerminated) Vivox.callbackInteger(rooms.onSessionTerminated, false);
    if (!isLogin) return;
    Vivox.loginSession = undefined;
    try { if (login) login.logout(); } catch (error) { }
    if (logins && logins.onDisconnected) Vivox.callbackInteger(logins.onDisconnected, false);
  },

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
