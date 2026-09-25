mergeInto(LibraryManager.library, {
  IndigiTrail_CollectTermCard: function(payloadJsonPtr) {
    try {
      var payloadJson = UTF8ToString(payloadJsonPtr || 0);
      if (!payloadJson) return;

      if (
        window.IndigiTrailUnityTermCardBridge &&
        typeof window.IndigiTrailUnityTermCardBridge.collect === "function"
      ) {
        window.IndigiTrailUnityTermCardBridge
          .collect(payloadJson)
          .catch(function(error) {
            console.warn("[IndigiTrail] Term Card sync queued for retry:", error);
          });
        return;
      }

      window.__indigiTrailPendingTermCards =
        window.__indigiTrailPendingTermCards || [];

      if (window.__indigiTrailPendingTermCards.indexOf(payloadJson) < 0) {
        window.__indigiTrailPendingTermCards.push(payloadJson);
      }
    } catch (error) {
      console.warn("[IndigiTrail] Term Card WebGL bridge error:", error);
    }
  }
});
