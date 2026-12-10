(() => {
    const element = document.getElementById("field-map");
    if (!element || !window.L) {
        return;
    }

    const latitude = Number(element.dataset.latitude);
    const longitude = Number(element.dataset.longitude);
    const hasCenter = Number.isFinite(latitude) && Number.isFinite(longitude);
    const map = L.map(element, { scrollWheelZoom: false });
    const bounds = L.latLngBounds([]);
    const layers = [];

    L.tileLayer(
        "https://server.arcgisonline.com/ArcGIS/rest/services/World_Topo_Map/MapServer/tile/{z}/{y}/{x}",
        {
            attribution: "Mapa © Esri",
            maxZoom: 20
        }
    ).addTo(map);

    const geoJson = element.dataset.geojson;
    if (geoJson) {
        try {
            const polygon = L.geoJSON(JSON.parse(geoJson), {
                style: {
                    color: "#173c2a",
                    fillColor: "#b7ed43",
                    fillOpacity: 0.35,
                    weight: 3
                }
            });
            const polygonBounds = polygon.getBounds();
            if (polygonBounds.isValid()) {
                bounds.extend(polygonBounds);
            }
            layers.push(polygon);
        } catch {
            showMapError("Não foi possível interpretar o limite geográfico cadastrado.");
        }
    }

    if (hasCenter) {
        layers.push(L.circleMarker([latitude, longitude], {
            radius: 7,
            color: "#173c2a",
            fillColor: "#b7ed43",
            fillOpacity: 1,
            weight: 2
        }));
        bounds.extend([latitude, longitude]);
    }

    if (bounds.isValid()) {
        map.fitBounds(bounds.pad(0.15), { maxZoom: 16 });
        layers.forEach(layer => layer.addTo(map));
    } else {
        map.remove();
        element.hidden = true;
        showMapError("Não há coordenadas geográficas válidas para exibir.");
    }

    function showMapError(message) {
        const errorElement = document.getElementById("field-map-error");
        if (errorElement) {
            errorElement.textContent = message;
            errorElement.hidden = false;
        }
    }
})();
