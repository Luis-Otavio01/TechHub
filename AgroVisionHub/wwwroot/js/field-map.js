(() => {
    const element = document.getElementById("field-map");
    if (!element || !window.L) {
        return;
    }

    const latitude = Number(element.dataset.latitude);
    const longitude = Number(element.dataset.longitude);
    const hasCenter = Number.isFinite(latitude) && Number.isFinite(longitude);
    const map = L.map(element, { scrollWheelZoom: false });
    const layers = [];

    // Não carregamos tiles externos: limites agrícolas não são enviados a provedores de mapas.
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
            }).addTo(map);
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
        }).addTo(map));
    }

    const bounds = L.latLngBounds([]);
    layers.forEach(layer => {
        const layerBounds = layer.getBounds();
        if (layerBounds.isValid()) {
            bounds.extend(layerBounds);
        }
    });

    if (bounds.isValid()) {
        map.fitBounds(bounds.pad(0.15), { maxZoom: 16 });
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
