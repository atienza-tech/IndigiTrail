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
  }
});
