// Auto-trigger if redirected with ?getLocation=true
window.onload = function () {
    const params = new URLSearchParams(window.location.search);
    if (params.get("getLocation") === "true") {
        getLocation();
    }
};

function getLocation() {
    if (navigator.geolocation) {
        navigator.geolocation.getCurrentPosition(showPosition, showError);
    } else {
        alert("Geolocation is not supported by your browser.");
    }
}

function showPosition(position) {
    document.getElementById("lat").value = position.coords.latitude;
    document.getElementById("lng").value = position.coords.longitude;

    fetch(`https://nominatim.openstreetmap.org/reverse?format=json&lat=${position.coords.latitude}&lon=${position.coords.longitude}`)
        .then(res => res.json())
        .then(data => {
            if (data.address) {
                //  Fixed field name mismatches
                document.querySelector("[name='City']").value =
                    data.address.city || data.address.town || data.address.village || "";

                document.querySelector("[name='State']").value =
                    data.address.state || "";

                document.querySelector("[name='PostalCode']").value =
                    data.address.postcode || "";

                document.querySelector("[name='StreetAddress']").value =
                    data.display_name || "";
            }
        })
        .catch(err => {
            alert("Failed to fetch address: " + err.message);
        });
}

function showError(error) {
    switch (error.code) {
        case error.PERMISSION_DENIED:
            alert("Location permission denied.");
            break;
        case error.POSITION_UNAVAILABLE:
            alert("Location information is unavailable.");
            break;
        case error.TIMEOUT:
            alert("Location request timed out.");
            break;
        default:
            alert("An unknown error occurred.");
    }
}