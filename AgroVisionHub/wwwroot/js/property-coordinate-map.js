(() => {
    const element = document.getElementById("property-coordinate-map");
    const status = document.querySelector("[data-property-coordinate-status]");

    if (!element) {
        return;
    }

    if (!window.L) {
        showStatus("O mapa não carregou. Você ainda pode preencher latitude e longitude manualmente.");
        return;
    }

    const latitudeInput = document.getElementById(element.dataset.latitudeInput || "");
    const longitudeInput = document.getElementById(element.dataset.longitudeInput || "");
    const map = L.map(element, { scrollWheelZoom: false });
    const coordinate = readCoordinates();
    const isReadonly = element.dataset.readonly === "true";
    let marker = null;

    L.tileLayer("https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png", {
        maxZoom: 19,
        attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
    }).addTo(map);

    map.fitWorld({ animate: false });

    if (coordinate) {
        setMarker(coordinate.latitude, coordinate.longitude);
        map.setView([coordinate.latitude, coordinate.longitude], 14);
        showStatus("Ponto carregado das coordenadas cadastradas. Clique no mapa para ajustá-lo.");
    }

    if (!isReadonly) {
        map.on("click", event => {
            setCoordinates(event.latlng.lat, event.latlng.lng, "Ponto marcado no mapa. Salve a propriedade para registrar esta localização.");
        });
    }

    [latitudeInput, longitudeInput].filter(Boolean).forEach(input => {
        input.addEventListener("input", updateFromFields);
        input.addEventListener("change", updateFromFields);
    });

    document.querySelector("[data-use-device-location]")?.addEventListener("click", () => {
        if (!navigator.geolocation) {
            showStatus("Este navegador não oferece localização do dispositivo. Marque o ponto no mapa ou digite as coordenadas.");
            return;
        }

        showStatus("Solicitando localização ao dispositivo...");
        navigator.geolocation.getCurrentPosition(
            position => {
                const { latitude, longitude } = position.coords;
                setCoordinates(latitude, longitude, "Localização atual carregada. Confirme se o dispositivo está na propriedade antes de salvar.");
                map.setView([latitude, longitude], 16);
            },
            () => showStatus("Não foi possível obter a localização. Verifique a permissão do navegador ou marque o mapa manualmente."),
            { enableHighAccuracy: true, timeout: 12000, maximumAge: 60000 }
        );
    });

    document.querySelector("[data-clear-location]")?.addEventListener("click", () => {
        if (latitudeInput) {
            latitudeInput.value = "";
            latitudeInput.dispatchEvent(new Event("input", { bubbles: true }));
        }
        if (longitudeInput) {
            longitudeInput.value = "";
            longitudeInput.dispatchEvent(new Event("input", { bubbles: true }));
        }
        marker?.remove();
        marker = null;
        showStatus("Ponto removido. As coordenadas não serão salvas.");
    });

    setTimeout(() => map.invalidateSize(), 100);

    function readCoordinates() {
        const latitude = latitudeInput?.value || element.dataset.latitude || "";
        const longitude = longitudeInput?.value || element.dataset.longitude || "";

        return isCoordinate(latitude, longitude)
            ? { latitude: Number(latitude), longitude: Number(longitude) }
            : null;
    }

    function updateFromFields() {
        const nextCoordinate = readCoordinates();
        if (nextCoordinate) {
            setMarker(nextCoordinate.latitude, nextCoordinate.longitude);
            map.setView([nextCoordinate.latitude, nextCoordinate.longitude], Math.max(map.getZoom(), 14));
            showStatus("Coordenadas atualizadas. Salve a propriedade para registrar a localização.");
            return;
        }

        if (latitudeInput?.value || longitudeInput?.value) {
            marker?.remove();
            marker = null;
            showStatus("Informe latitude e longitude válidas em conjunto.");
        }
    }

    function setCoordinates(latitude, longitude, message) {
        if (!isCoordinate(latitude, longitude)) {
            showStatus("O ponto selecionado não contém coordenadas válidas.");
            return;
        }

        const roundedLatitude = Number(latitude).toFixed(6);
        const roundedLongitude = Number(longitude).toFixed(6);

        if (latitudeInput) {
            latitudeInput.value = roundedLatitude;
            latitudeInput.dispatchEvent(new Event("input", { bubbles: true }));
            latitudeInput.dispatchEvent(new Event("change", { bubbles: true }));
        }
        if (longitudeInput) {
            longitudeInput.value = roundedLongitude;
            longitudeInput.dispatchEvent(new Event("input", { bubbles: true }));
            longitudeInput.dispatchEvent(new Event("change", { bubbles: true }));
        }

        setMarker(Number(roundedLatitude), Number(roundedLongitude));
        showStatus(message);
    }

    function setMarker(latitude, longitude) {
        const point = [latitude, longitude];
        if (marker) {
            marker.setLatLng(point);
        } else {
            marker = L.circleMarker(point, {
                radius: 9,
                color: "#123425",
                fillColor: "#b7ed43",
                fillOpacity: 1,
                weight: 3
            }).addTo(map);
            marker.bindPopup("Localização da propriedade");
        }

    }

    function isCoordinate(latitude, longitude) {
        if (latitude === "" || longitude === "") {
            return false;
        }

        const numericLatitude = Number(latitude);
        const numericLongitude = Number(longitude);
        return Number.isFinite(numericLatitude)
            && numericLatitude >= -90
            && numericLatitude <= 90
            && Number.isFinite(numericLongitude)
            && numericLongitude >= -180
            && numericLongitude <= 180;
    }

    function showStatus(message) {
        if (status) {
            status.textContent = message;
        }
    }
})();
