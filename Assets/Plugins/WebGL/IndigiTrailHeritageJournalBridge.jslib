// Separate journal bridge; leaves the existing scene-save bridge untouched.
mergeInto(LibraryManager.library, {
  IndigiTrailJournal_Load: function(receiverPtr, requestIdPtr, accountPtr) {
    var receiver = UTF8ToString(receiverPtr);
    var requestId = UTF8ToString(requestIdPtr);
    var expectedAccount = UTF8ToString(accountPtr);
    var bridge = typeof window !== "undefined"
      ? window.IndigiTrailHeritageJournalBridge : null;
    var respond = function(result) {
      SendMessage(receiver, "OnWebJournalLoadResponse", JSON.stringify(result));
    };
    if (!bridge || typeof bridge.loadJournalProgress !== "function") {
      respond({success:false, requestId:requestId, accountId:expectedAccount, error:"Journal website service is unavailable."});
      return;
    }
    try {
      Promise.resolve(bridge.loadJournalProgress()).then(function(result) {
        respond({success:true, requestId:requestId,
          accountId:result.accountId || "", found:!!result.found,
          payloadJson:result.payloadJson || "", error:""});
      }).catch(function(error) {
        respond({success:false, requestId:requestId, accountId:expectedAccount,
          error:String(error && error.message || error)});
      });
    } catch (error) {
      respond({success:false, requestId:requestId, accountId:expectedAccount,
        error:String(error && error.message || error)});
    }
  },

  IndigiTrailJournal_Save: function(receiverPtr, requestIdPtr, accountPtr, payloadPtr) {
    var receiver = UTF8ToString(receiverPtr);
    var requestId = UTF8ToString(requestIdPtr);
    var expectedAccount = UTF8ToString(accountPtr);
    var payloadJson = UTF8ToString(payloadPtr);
    var bridge = typeof window !== "undefined"
      ? window.IndigiTrailHeritageJournalBridge : null;
    var respond = function(result) {
      SendMessage(receiver, "OnWebJournalSaveResponse", JSON.stringify(result));
    };
    if (!bridge || typeof bridge.mergeJournalProgress !== "function") {
      respond({success:false, requestId:requestId, accountId:expectedAccount, error:"Journal website service is unavailable."});
      return;
    }
    try {
      Promise.resolve(bridge.mergeJournalProgress(payloadJson)).then(function(result) {
        respond({success:true, requestId:requestId,
          accountId:result.accountId || "", payloadJson:result.payloadJson || "", error:""});
      }).catch(function(error) {
        respond({success:false, requestId:requestId, accountId:expectedAccount,
          error:String(error && error.message || error)});
      });
    } catch (error) {
      respond({success:false, requestId:requestId, accountId:expectedAccount,
        error:String(error && error.message || error)});
    }
  }
});
