// FrogsPadRumble (Nov 2026): controller rumble in web browsers, for Controllers.cs.
// Unity's Input System can't rumble in a browser, so this uses the browser's own Gamepad API
// "dual-rumble" effect (Chrome, Edge, Firefox and Safari, including Safari on iPad).
// Safari has vibrationActuator but no effects list, so having an actuator is enough.
//
// Also the phone's own vibration for PhoneVibration.cs: navigator.vibrate, on touch screens
// only (Chrome and Firefox on Android have it; Safari on iPhone doesn't offer it to pages).
mergeInto(LibraryManager.library, {
  // Dec 2026: does this device have a touch screen? (Unity's own answer is "yes" in every
  // browser, even on an iMac, so the tutorial asked computer players to use their finger.)
  FrogsHasTouchScreen: function () {
    try {
      if (navigator.maxTouchPoints > 0) return 1;
      if (window.matchMedia && window.matchMedia("(any-pointer: coarse)").matches) return 1;
    } catch (e) {}
    return 0;
  },

  // Dec 2026: how far into the music are we, in seconds (-1 = not playing)? Unity doesn't know in
  // a browser, so AudioDirector.cs asks here. "seconds" is the length of the tune it means; if two
  // copies are playing (one ringing out under the next), it's the newer one.
  FrogsMusicPosition: function (seconds) {
    var best = -1;
    try {
      if (typeof WEBAudio === "undefined") return -1;
      for (var k in WEBAudio.audioInstances) {
        var c = WEBAudio.audioInstances[k], s = c && c.source;
        if (!s || s.isPausedMockNode) continue;
        var m = s.mediaElement, d = m ? m.duration : (s.buffer ? s.buffer.duration : 0);
        if (!(Math.abs(d - seconds) < 0.6)) continue;
        var t = m ? m.currentTime : s.estimatePlaybackPosition();
        if (t >= 0 && t <= d + 0.5 && (best < 0 || t < best)) best = t;
      }
    } catch (e) {}
    return best;
  },

  FrogsCanVibrate: function () {
    try {
      return (typeof navigator.vibrate === "function" && navigator.maxTouchPoints > 0) ? 1 : 0;
    } catch (e) {}
    return 0;
  },

  // Safari on iPad and iPhone has no controller rumble for web pages (WebKit bug 263022).
  // iPads in desktop mode say "Macintosh", so a touch screen gives them away.
  FrogsIsAppleMobileWeb: function () {
    try {
      var ua = navigator.userAgent || "";
      if (/iPad|iPhone|iPod/.test(ua)) return 1;
      if (/Macintosh/.test(ua) && navigator.maxTouchPoints > 1) return 1;
    } catch (e) {}
    return 0;
  },

  FrogsVibrate: function (milliseconds) {
    try { navigator.vibrate(milliseconds); } catch (e) {}
  },

  FrogsPadCanRumble: function () {
    try {
      var pads = navigator.getGamepads ? navigator.getGamepads() : [];
      for (var i = 0; i < pads.length; i++) {
        var p = pads[i];
        if (!p || !p.connected) continue;
        if (p.vibrationActuator) return 1;
        if (p.hapticActuators && p.hapticActuators.length) return 1;
      }
    } catch (e) {}
    return 0;
  },

  FrogsPadRumble: function (strong, weak, milliseconds) {
    try {
      var pads = navigator.getGamepads ? navigator.getGamepads() : [];
      for (var i = 0; i < pads.length; i++) {
        var p = pads[i];
        if (!p || !p.connected) continue;
        var a = p.vibrationActuator;
        var r = null;
        if (a) {
          if (milliseconds <= 0) {
            r = a.reset ? a.reset() : a.playEffect("dual-rumble", { duration: 0, strongMagnitude: 0, weakMagnitude: 0 });
          } else {
            r = a.playEffect("dual-rumble", { startDelay: 0, duration: milliseconds, strongMagnitude: strong, weakMagnitude: weak });
          }
        } else if (p.hapticActuators && p.hapticActuators.length && milliseconds > 0) {
          r = p.hapticActuators[0].pulse(Math.max(strong, weak), milliseconds); // older Firefox
        }
        if (r && r.catch) r.catch(function () {});
      }
    } catch (e) {}
  }
});
