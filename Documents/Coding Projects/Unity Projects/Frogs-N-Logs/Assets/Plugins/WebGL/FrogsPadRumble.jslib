// FrogsPadRumble (Nov 2026): controller rumble in web browsers, for Controllers.cs.
// Unity's Input System can't rumble in a browser, so this uses the browser's own Gamepad API
// "dual-rumble" effect (Chrome, Edge, Firefox and Safari, including Safari on iPad).
// Safari has vibrationActuator but no effects list, so having an actuator is enough.
mergeInto(LibraryManager.library, {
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
