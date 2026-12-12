mergeInto(LibraryManager.library, {
    DigitalTwinCameraFeedClick__deps: ['$UTF8ToString'],
    DigitalTwinCameraFeedClick: function (jsonPointer) {
        var detail = JSON.parse(UTF8ToString(jsonPointer));
        var type = "ON_CameraFeed_CLICK";

        if (window.parent !== window) {
            var parentUrl = window.digitalTwinCameraFeedParentOrigin || document.referrer || window.location.origin;
            try {
                var origin = new URL(parentUrl).origin;
                if (origin !== "null")
                    window.parent.postMessage({type: type, detail: detail}, origin);
            } catch (error) {
                // An invalid parent origin must not prevent local event delivery.
            }
        }

        window.dispatchEvent(new CustomEvent(type, {detail: detail}));
    }
});
