mergeInto(LibraryManager.library, {
  $IndigiTrailSaveBridgeUtils: {
    getBridge: function () {
      try {
        if (typeof window !== "undefined" &&
            window.IndigiTrailUnitySaveBridge) {
          return window.IndigiTrailUnitySaveBridge;
        }
      } catch (ignoredWindowError) {
      }

      try {
        if (typeof window !== "undefined" &&
            window.parent &&
            window.parent !== window &&
            window.parent.IndigiTrailUnitySaveBridge) {
          return window.parent.IndigiTrailUnitySaveBridge;
        }
      } catch (ignoredParentError) {
      }

      return null;
    },

    errorText: function (error) {
      if (!error) {
        return "Unknown website bridge error.";
      }

      return error.message ? String(error.message) : String(error);
    },

    accountIdFrom: function (value) {
      if (typeof value === "string") {
        return value;
      }

      if (!value) {
        return "";
      }

      return value.accountId || value.uid || value.userId || value.studentId
        ? String(
            value.accountId || value.uid || value.userId || value.studentId
          )
        : "";
    },

    payloadJsonFrom: function (value) {
      if (value === null || typeof value === "undefined") {
        return "";
      }

      if (typeof value === "string") {
        return value;
      }

      try {
        return JSON.stringify(value);
      } catch (ignoredSerializationError) {
        return "";
      }
    },

    // Reference-only integration fallback: Firebase Auth normally persists the
    // signed-in user in same-origin browser storage. Reading only the UID lets
    // Unity partition its local recovery data without changing the website.
    // An explicitly exposed website bridge remains the preferred source.
    findFirebaseAccount: function () {
      return new Promise(function (resolve, reject) {
        try {
          for (var i = 0; i < window.localStorage.length; i++) {
            var key = window.localStorage.key(i);

            if (!key || key.indexOf("firebase:authUser:") !== 0) {
              continue;
            }

            var stored = window.localStorage.getItem(key);

            if (typeof stored === "string") {
              stored = JSON.parse(stored);
            }

            if (stored && stored.uid) {
              resolve({ accountId: String(stored.uid) });
              return;
            }
          }
        } catch (ignoredLocalStorageError) {
        }

        if (typeof indexedDB === "undefined") {
          reject(new Error("Firebase account storage is unavailable."));
          return;
        }

        var openRequest;

        try {
          openRequest = indexedDB.open("firebaseLocalStorageDb");
        } catch (openError) {
          reject(openError);
          return;
        }

        openRequest.onerror = function () {
          reject(openRequest.error || new Error("Could not read Firebase Auth."));
        };

        openRequest.onsuccess = function () {
          var database = openRequest.result;
          var storeName = "firebaseLocalStorage";

          if (!database.objectStoreNames.contains(storeName)) {
            database.close();
            reject(new Error("No signed-in Firebase account was found."));
            return;
          }

          var transaction = database.transaction(storeName, "readonly");
          var request = transaction.objectStore(storeName).getAll();

          request.onerror = function () {
            database.close();
            reject(request.error || new Error("Could not read Firebase Auth."));
          };

          request.onsuccess = function () {
            var rows = request.result || [];

            for (var rowIndex = 0; rowIndex < rows.length; rowIndex++) {
              var row = rows[rowIndex];
              var value = row && row.value ? row.value : row;

              if (typeof value === "string") {
                try {
                  value = JSON.parse(value);
                } catch (ignoredStoredValueError) {
                  value = null;
                }
              }

              if (value && value.uid) {
                database.close();
                resolve({ accountId: String(value.uid) });
                return;
              }
            }

            database.close();
            reject(new Error("No signed-in Firebase account was found."));
          };
        };
      });
    },

    send: function (receiverName, methodName, payload) {
      SendMessage(receiverName, methodName, JSON.stringify(payload));
    }
  },

  IndigiTrailSave_RequestAccount__deps: ["$IndigiTrailSaveBridgeUtils"],
  IndigiTrailSave_RequestAccount: function (receiverNamePointer) {
    var receiverName = UTF8ToString(receiverNamePointer);
    var bridge = IndigiTrailSaveBridgeUtils.getBridge();

    try {
      var accountPromise = bridge &&
        typeof bridge.getAccountContext === "function"
        ? bridge.getAccountContext()
        : IndigiTrailSaveBridgeUtils.findFirebaseAccount();

      Promise.resolve(accountPromise)
        .then(function (result) {
          IndigiTrailSaveBridgeUtils.send(
            receiverName,
            "OnWebAccountResponse",
            {
              success: true,
              accountId: IndigiTrailSaveBridgeUtils.accountIdFrom(result),
              error: ""
            }
          );
        })
        .catch(function (error) {
          IndigiTrailSaveBridgeUtils.send(
            receiverName,
            "OnWebAccountResponse",
            {
              success: false,
              accountId: "",
              error: IndigiTrailSaveBridgeUtils.errorText(error)
            }
          );
        });
    } catch (error) {
      IndigiTrailSaveBridgeUtils.send(
        receiverName,
        "OnWebAccountResponse",
        {
          success: false,
          accountId: "",
          error: IndigiTrailSaveBridgeUtils.errorText(error)
        }
      );
    }
  },

  IndigiTrailSave_LoadScene__deps: ["$IndigiTrailSaveBridgeUtils"],
  IndigiTrailSave_LoadScene: function (
    receiverNamePointer,
    sceneKeyPointer
  ) {
    var receiverName = UTF8ToString(receiverNamePointer);
    var sceneKey = UTF8ToString(sceneKeyPointer);
    var bridge = IndigiTrailSaveBridgeUtils.getBridge();

    if (!bridge || typeof bridge.loadSceneProgress !== "function") {
      IndigiTrailSaveBridgeUtils.send(
        receiverName,
        "OnWebLoadResponse",
        {
          success: false,
          found: false,
          sceneKey: sceneKey,
          payloadJson: "",
          error: "Website loadSceneProgress function is unavailable."
        }
      );
      return;
    }

    try {
      Promise.resolve(bridge.loadSceneProgress(sceneKey))
        .then(function (result) {
          var rawPayload = typeof result === "string"
            ? result
            : result && typeof result.payloadJson !== "undefined"
              ? result.payloadJson
              : result && typeof result.payload !== "undefined"
                ? result.payload
                : null;
          var payloadJson =
            IndigiTrailSaveBridgeUtils.payloadJsonFrom(rawPayload);
          var found = typeof result === "string"
            ? result.length > 0
            : !!(result && typeof result.found !== "undefined"
              ? result.found
              : payloadJson.length > 0);

          IndigiTrailSaveBridgeUtils.send(
            receiverName,
            "OnWebLoadResponse",
            {
              success: true,
              found: found,
              sceneKey: sceneKey,
              payloadJson: payloadJson,
              resetEpoch: Number(result && result.resetEpoch) || 0,
              error: ""
            }
          );
        })
        .catch(function (error) {
          IndigiTrailSaveBridgeUtils.send(
            receiverName,
            "OnWebLoadResponse",
            {
              success: false,
              found: false,
              sceneKey: sceneKey,
              payloadJson: "",
              error: IndigiTrailSaveBridgeUtils.errorText(error)
            }
          );
        });
    } catch (error) {
      IndigiTrailSaveBridgeUtils.send(
        receiverName,
        "OnWebLoadResponse",
        {
          success: false,
          found: false,
          sceneKey: sceneKey,
          payloadJson: "",
          error: IndigiTrailSaveBridgeUtils.errorText(error)
        }
      );
    }
  },

  IndigiTrailSave_SaveScene__deps: ["$IndigiTrailSaveBridgeUtils"],
  IndigiTrailSave_SaveScene: function (
    receiverNamePointer,
    requestIdPointer,
    sceneKeyPointer,
    payloadJsonPointer,
    resetEpoch
  ) {
    var receiverName = UTF8ToString(receiverNamePointer);
    var requestId = UTF8ToString(requestIdPointer);
    var sceneKey = UTF8ToString(sceneKeyPointer);
    var payloadJson = UTF8ToString(payloadJsonPointer);
    var bridge = IndigiTrailSaveBridgeUtils.getBridge();

    if (!bridge || typeof bridge.saveSceneProgress !== "function") {
      IndigiTrailSaveBridgeUtils.send(
        receiverName,
        "OnWebSaveResponse",
        {
          success: false,
          requestId: requestId,
          sceneKey: sceneKey,
          error: "Website saveSceneProgress function is unavailable."
        }
      );
      return;
    }

    try {
      Promise.resolve(bridge.saveSceneProgress(sceneKey, payloadJson, resetEpoch))
        .then(function () {
          IndigiTrailSaveBridgeUtils.send(
            receiverName,
            "OnWebSaveResponse",
            {
              success: true,
              requestId: requestId,
              sceneKey: sceneKey,
              error: ""
            }
          );
        })
        .catch(function (error) {
          IndigiTrailSaveBridgeUtils.send(
            receiverName,
            "OnWebSaveResponse",
            {
              success: false,
              requestId: requestId,
              sceneKey: sceneKey,
              error: IndigiTrailSaveBridgeUtils.errorText(error)
            }
          );
        });
    } catch (error) {
      IndigiTrailSaveBridgeUtils.send(
        receiverName,
        "OnWebSaveResponse",
        {
          success: false,
          requestId: requestId,
          sceneKey: sceneKey,
          error: IndigiTrailSaveBridgeUtils.errorText(error)
        }
      );
    }
  }
});
