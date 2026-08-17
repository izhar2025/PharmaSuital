// ============================================================================
// API HELPER - WORKS LOCAL + IIS + VIRTUAL DIRECTORY
// ============================================================================

const ApiHelper = (function () {

    function getBasePath() {
        if (window.APP_CONFIG && window.APP_CONFIG.basePath) {
            return window.APP_CONFIG.basePath;
        }
        return '/';
    }

    function getApiBase() {
        if (window.APP_CONFIG && window.APP_CONFIG.apiBase) {
            return window.APP_CONFIG.apiBase;
        }
        return getBasePath() + 'api/';
    }

    function buildUrl(endpoint) {
        return getApiBase() + endpoint;
    }

    function get(endpoint, data = {}) {
        return $.ajax({
            url: buildUrl(endpoint),
            method: 'GET',
            data: data
        });
    }

    function post(endpoint, data = {}) {
        return $.ajax({
            url: buildUrl(endpoint),
            method: 'POST',
            data: data
        });
    }

    return {
        get,
        post,
        buildUrl
    };

})();
