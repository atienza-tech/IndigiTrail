mergeInto(LibraryManager.library, {
  $IndigiTrailAchievementBridgeUtils: {
    getBridge: function () {
      try {
        if (typeof window !== "undefined" && window.IndigiTrailUnityAchievementBridge) {
          return window.IndigiTrailUnityAchievementBridge;
        }
      } catch (ignored) {}

      try {
        if (typeof window !== "undefined" && window.parent && window.parent !== window &&
            window.parent.IndigiTrailUnityAchievementBridge) {
          return window.parent.IndigiTrailUnityAchievementBridge;
        }
      } catch (ignoredParent) {}

      return null;
    },

    send: function (receiverName, payload) {
      SendMessage(receiverName, "OnWebAchievementsLoaded", JSON.stringify(payload));
    },

    errorText: function (error) {
      return error && error.message ? String(error.message) : String(error || "Unknown achievement bridge error.");
    }
  },

  IndigiTrail_Achievements_Request__deps: ["$IndigiTrailAchievementBridgeUtils"],
  IndigiTrail_Achievements_Request: function (receiverNamePtr) {
    var receiverName = UTF8ToString(receiverNamePtr);
    var bridge = IndigiTrailAchievementBridgeUtils.getBridge();

    if (!bridge || typeof bridge.loadUnlocked !== "function") {
      IndigiTrailAchievementBridgeUtils.send(receiverName, {
        success: false,
        achievementIds: [],
        error: "Website achievement bridge is unavailable."
      });
      return;
    }

    Promise.resolve(bridge.loadUnlocked())
      .then(function (result) {
        IndigiTrailAchievementBridgeUtils.send(receiverName, {
          success: true,
          achievementIds: Array.isArray(result) ? result : [],
          error: ""
        });
      })
      .catch(function (error) {
        IndigiTrailAchievementBridgeUtils.send(receiverName, {
          success: false,
          achievementIds: [],
          error: IndigiTrailAchievementBridgeUtils.errorText(error)
        });
      });
  },

  IndigiTrail_Achievements_Unlock__deps: ["$IndigiTrailAchievementBridgeUtils"],
  IndigiTrail_Achievements_Unlock: function (payloadJsonPtr) {
    try {
      var payloadJson = UTF8ToString(payloadJsonPtr || 0);
      if (!payloadJson) return;

      var bridge = IndigiTrailAchievementBridgeUtils.getBridge();
      if (bridge && typeof bridge.unlock === "function") {
        Promise.resolve(bridge.unlock(payloadJson)).catch(function (error) {
          console.warn("[IndigiTrail] Achievement sync queued for retry:", error);
        });
        return;
      }

      window.__indigiTrailPendingAchievements = window.__indigiTrailPendingAchievements || [];
      if (window.__indigiTrailPendingAchievements.indexOf(payloadJson) < 0) {
        window.__indigiTrailPendingAchievements.push(payloadJson);
      }
    } catch (error) {
      console.warn("[IndigiTrail] Achievement WebGL bridge error:", error);
    }
  }
});
