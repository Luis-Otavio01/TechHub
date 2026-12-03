(() => {
    const element = document.getElementById("farm-map");
    if (!element || !window.L) {
        return;
    }

    const map = L.map(element, { scrollWheelZoom: false });
    const bounds = L.latLngBounds([]);
    let hasGeometry = false;

    L.tileLayer("https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png", {
        maxZoom: 19,
        attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
    }).addTo(map);

    try {
        const properties = JSON.parse(element.dataset.properties || "[]");
        const fields = JSON.parse(element.dataset.fields || "[]");

        properties.forEach(property => {
            if (!isCoordinate(property.latitude, property.longitude)) {
                return;
            }

            const marker = L.circleMarker([property.latitude, property.longitude], {
                radius: 9,
                color: "#173c2a",
                fillColor: "#173c2a",
                fillOpacity: 0.9,
                weight: 2
            }).addTo(map);
            marker.bindPopup(popupContent(
                property.name,
                `${property.city}, ${property.state}`,
                null));
            bounds.extend(marker.getLatLng());
            hasGeometry = true;
        });

        fields.forEach(field => {
            if (field.boundaryCoordinates) {
                const geoJson = JSON.parse(field.boundaryCoordinates);
                const polygon = L.geoJSON(geoJson, {
                    style: {
                        color: "#173c2a",
                        fillColor: "#b7ed43",
                        fillOpacity: 0.35,
                        weight: 2
                    }
                }).addTo(map);
                polygon.eachLayer(layer => {
                    layer.bindPopup(popupContent(
                        field.name,
                        `${field.propertyName} · ${Number(field.areaHectares).toFixed(2)} ha`,
                        field.operationCount));
                });
                if (polygon.getBounds().isValid()) {
                    bounds.extend(polygon.getBounds());
                    hasGeometry = true;
                }
            } else if (isCoordinate(field.latitude, field.longitude)) {
                const marker = L.circleMarker([field.latitude, field.longitude], {
                    radius: 7,
                    color: "#173c2a",
                    fillColor: "#b7ed43",
                    fillOpacity: 1,
                    weight: 2
                }).addTo(map);
                marker.bindPopup(popupContent(
                    field.name,
                    `${field.propertyName} · ${Number(field.areaHectares).toFixed(2)} ha`,
                    field.operationCount));
                bounds.extend(marker.getLatLng());
                hasGeometry = true;
            }
        });
    } catch {
        showMessage("Não foi possível interpretar uma das geometrias cadastradas.");
    }

    if (hasGeometry && bounds.isValid()) {
        map.fitBounds(bounds.pad(0.15), { maxZoom: 15 });
    } else {
        map.remove();
        element.hidden = true;
        showMessage("Não há coordenadas ou polígonos válidos para os filtros selecionados.");
    }

    function isCoordinate(latitude, longitude) {
        return Number.isFinite(Number(latitude))
            && Number.isFinite(Number(longitude))
            && latitude !== null
            && longitude !== null;
    }

    function popupContent(title, subtitle, operationCount) {
        const container = document.createElement("div");
        const heading = document.createElement("strong");
        heading.textContent = title;
        const detail = document.createElement("div");
        detail.textContent = subtitle;
        container.append(heading, detail);
        if (operationCount !== null) {
            const operations = document.createElement("div");
            operations.textContent = `Operações confirmadas: ${operationCount}`;
            container.append(operations);
        }
        return container;
    }

    function showMessage(message) {
        const errorElement = document.getElementById("farm-map-error");
        if (errorElement) {
            errorElement.textContent = message;
            errorElement.hidden = false;
        }
    }
})();
