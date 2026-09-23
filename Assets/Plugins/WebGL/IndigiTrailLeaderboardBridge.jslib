mergeInto(LibraryManager.library, {
  IndigiTrail_AwardLeaderboardPoints: function(payloadJsonPtr) {
    try {
      var payloadJson = UTF8ToString(payloadJsonPtr || 0);
      if (!payloadJson) return;

      if (
        window.IndigiTrailUnityLeaderboardBridge &&
        typeof window.IndigiTrailUnityLeaderboardBridge.award === "function"
      ) {
        window.IndigiTrailUnityLeaderboardBridge
          .award(payloadJson)
          .catch(function(error) {
            console.warn(
              "[IndigiTrail] Leaderboard reward sync queued for retry:",
              error
            );
          });
        return;
      }

      window.__indigiTrailPendingLeaderboardAwards =
        window.__indigiTrailPendingLeaderboardAwards || [];

      if (window.__indigiTrailPendingLeaderboardAwards.indexOf(payloadJson) < 0) {
        window.__indigiTrailPendingLeaderboardAwards.push(payloadJson);
      }
    } catch (error) {
      console.warn("[IndigiTrail] Leaderboard WebGL bridge error:", error);
    }
  },

  IndigiTrail_RequestClassLeaderboard: function(receiverPtr, methodPtr) {
    var receiver = "";
    var method = "";

    try {
      receiver = UTF8ToString(receiverPtr || 0);
      method = UTF8ToString(methodPtr || 0);

      if (!receiver || !method) return;

      var deliver = function(payload) {
        var json = "";

        try {
          json = JSON.stringify(payload || {
            success: false,
            error: "Empty leaderboard response."
          });
        } catch (error) {
          json = JSON.stringify({
            success: false,
            error: "Leaderboard response could not be serialized."
          });
        }

        if (
          window.__indigiTrailSendUnityMessage &&
          typeof window.__indigiTrailSendUnityMessage === "function"
        ) {
          window.__indigiTrailSendUnityMessage(receiver, method, json);
          return;
        }

        if (typeof SendMessage === "function") {
          SendMessage(receiver, method, json);
          return;
        }

        console.warn(
          "[IndigiTrail] Unity leaderboard response could not be delivered."
        );
      };

      if (
        window.IndigiTrailUnityLeaderboardBridge &&
        typeof window.IndigiTrailUnityLeaderboardBridge.getClassLeaderboard === "function"
      ) {
        window.IndigiTrailUnityLeaderboardBridge
          .getClassLeaderboard()
          .then(deliver)
          .catch(function(error) {
            deliver({
              success: false,
              error: error && error.message
                ? error.message
                : "The class leaderboard could not be loaded."
            });
          });
        return;
      }

      deliver({
        success: false,
        error: "The website leaderboard bridge is not ready."
      });
    } catch (error) {
      console.warn("[IndigiTrail] Leaderboard request bridge error:", error);

      if (
        receiver &&
        method &&
        window.__indigiTrailSendUnityMessage
      ) {
        window.__indigiTrailSendUnityMessage(
          receiver,
          method,
          JSON.stringify({
            success: false,
            error: "The class leaderboard request failed."
          })
        );
      }
    }
  }
});
