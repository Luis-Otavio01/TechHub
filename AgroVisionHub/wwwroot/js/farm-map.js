(() => {
  const element = document.getElementById("farm-map");
  if (!element) return;

  const properties = (JSON.parse(element.dataset.properties || "[]") || []).map(
    (property) => ({
      name: property.name ?? property.Name,
      city: property.city ?? property.City,
      state: property.state ?? property.State,
      latitude: property.latitude ?? property.Latitude,
      longitude: property.longitude ?? property.Longitude,
    }),
  );
  const fields = (JSON.parse(element.dataset.fields || "[]") || []).map(
    (field) => ({
      id: field.id ?? field.Id,
      propertyId: field.propertyId ?? field.PropertyId,
      name: field.name ?? field.Name,
      propertyName: field.propertyName ?? field.PropertyName,
      areaHectares: field.areaHectares ?? field.AreaHectares,
      calculatedAreaHectares:
        field.calculatedAreaHectares ?? field.CalculatedAreaHectares,
      latitude: field.latitude ?? field.Latitude,
      longitude: field.longitude ?? field.Longitude,
      boundaryCoordinates:
        field.boundaryCoordinates ?? field.BoundaryCoordinates,
      operationCount: field.operationCount ?? field.OperationCount,
      soilType: field.soilType ?? field.SoilType,
      cropType: field.cropType ?? field.CropType,
      plantingDate: field.plantingDate ?? field.PlantingDate,
      expectedHarvestDate:
        field.expectedHarvestDate ?? field.ExpectedHarvestDate,
      openAlertCount: field.openAlertCount ?? field.OpenAlertCount,
      assignedAlertCount: field.assignedAlertCount ?? field.AssignedAlertCount,
    }),
  );

  if (!fields.length && !properties.length) return;

  if (!window.L) {
    renderFallbackMap(element, fields, properties);
    return;
  }

  const map = L.map(element, {
    crs: L.CRS.EPSG3857,
    zoomControl: true,
    scrollWheelZoom: true,
    attributionControl: false,
  });

  const bounds = L.latLngBounds([]);

  const ruralMap = L.tileLayer(
    "https://server.arcgisonline.com/ArcGIS/rest/services/World_Topo_Map/MapServer/tile/{z}/{y}/{x}",
    { attribution: "Mapa © Esri", maxZoom: 20 },
  ).addTo(map);

  const satellite = L.tileLayer(
    "https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}",
    { attribution: "Imagens © Esri", maxZoom: 20 },
  );

  const satelliteLabels = L.tileLayer(
    "https://services.arcgisonline.com/ArcGIS/rest/services/Reference/World_Boundaries_and_Places/MapServer/tile/{z}/{y}/{x}",
    { attribution: "Rótulos © Esri", maxZoom: 20, pane: "overlayPane" },
  );

  const mapLabels = L.tileLayer(
    "https://services.arcgisonline.com/ArcGIS/rest/services/Canvas/World_Dark_Gray_Base/MapServer/tile/{z}/{y}/{x}",
    { attribution: "Mapas © Esri", maxZoom: 20 },
  );

  L.control
    .layers(
      { "Mapa rural claro": ruralMap, Satélite: satellite },
      { "Nomes e limites": satelliteLabels },
      { position: "topright", collapsed: false },
    )
    .addTo(map);

  L.control
    .attribution({ position: "bottomright", prefix: false })
    .addAttribution("Agro Vision Hub · Visualização simulada")
    .addTo(map);

  const palette = {
    Soja: ["#9fcb52", "#4e7a35"],
    Milho: ["#e5c95a", "#a06d24"],
    Algodão: ["#86cbb7", "#397f70"],
    Feijão: ["#d69c73", "#8b5a3c"],
    Reserva: ["#6aaa7a", "#315c43"],
    "Cana-de-açúcar": ["#a6c96a", "#55702f"],
    Amendoim: ["#d9b469", "#87603c"],
    Café: ["#a77b54", "#67462f"],
    Citros: ["#f3bf4f", "#a3651d"],
  };

  fields.forEach((field) => {
    let geometry = null;
    if (field.boundaryCoordinates) {
      try {
        geometry = JSON.parse(field.boundaryCoordinates);
      } catch {
        geometry = null;
      }
    }

    const colors = palette[field.cropType] || ["#a9c96d", "#486c34"];

    if (geometry) {
      const polygon = L.geoJSON(geometry, {
        style: {
          color: colors[1],
          fillColor: colors[0],
          fillOpacity: 0.76,
          weight: 2.5,
          lineJoin: "round",
        },
      }).addTo(map);

      polygon.bindTooltip(
        `<strong>${escapeHtml(field.name)}</strong><br>${escapeHtml(field.cropType)} · ${Number(field.areaHectares).toFixed(2)} ha`,
        {
          sticky: true,
          direction: "top",
          className: "farm-map-tooltip",
        },
      );

      polygon.bindPopup(popupContent(field), { maxWidth: 280 });
      polygon.eachLayer((layer) => {
        layer.on("mouseover", () =>
          layer.setStyle({ fillOpacity: 0.92, weight: 4 }),
        );
        layer.on("mouseout", () =>
          layer.setStyle({ fillOpacity: 0.76, weight: 2.5 }),
        );
      });

      if (polygon.getBounds().isValid()) bounds.extend(polygon.getBounds());
    } else if (isCoordinate(field.latitude, field.longitude)) {
      const marker = L.circleMarker([field.latitude, field.longitude], {
        radius: 12,
        color: colors[1],
        fillColor: colors[0],
        fillOpacity: 0.9,
        weight: 3,
      }).addTo(map);
      marker.bindPopup(popupContent(field));
      bounds.extend(marker.getLatLng());
    }
  });

  properties.forEach((property) => {
    if (!isCoordinate(property.latitude, property.longitude)) return;
    const marker = L.marker([property.latitude, property.longitude], {
      icon: L.divIcon({
        className: "farm-property-marker",
        html: `<div class="farm-property-marker__pin"><span>AV</span></div>`,
        iconSize: [48, 48],
        iconAnchor: [24, 48],
        popupAnchor: [0, -42],
      }),
    }).addTo(map);
    marker.bindPopup(
      `<strong>${escapeHtml(property.name)}</strong><br>${escapeHtml(property.city)}, ${escapeHtml(property.state)}`,
    );
    bounds.extend(marker.getLatLng());
  });

  if (bounds.isValid()) {
    map.fitBounds(bounds.pad(0.12), { maxZoom: 14 });
  } else {
    map.setView([-16.47, -54.635], 13);
  }

  if (fields.length) {
    const legend = L.control({ position: "bottomleft" });
    legend.onAdd = () => {
      const container = L.DomUtil.create("div", "farm-map-legend");
      const cropTypes = [...new Set(fields.map((field) => field.cropType).filter(Boolean))]
        .sort((left, right) => left.localeCompare(right, "pt-BR"));
      const items = cropTypes
        .map((cropType) => {
          const colors = palette[cropType] || ["#a9c96d", "#486c34"];
          return `<div><i style="background:${colors[0]}"></i>${escapeHtml(cropType)}</div>`;
        })
        .join("");
      container.innerHTML = `<strong>Legenda dos talhões</strong>${items}`;
      return container;
    };
    legend.addTo(map);
  }

  setTimeout(() => map.invalidateSize(), 200);

  function popupContent(field) {
    const planting = field.plantingDate
      ? formatDate(field.plantingDate)
      : "Não informado";
    const harvest = field.expectedHarvestDate
      ? formatDate(field.expectedHarvestDate)
      : "Não informada";
    const soil = field.soilType || "Não informado";
    return `<div class="farm-map-popup">
            <span class="farm-map-popup__kicker">TALHÃO</span>
            <strong>${escapeHtml(field.name)}</strong>
            <div class="farm-map-popup__grid">
                <span>${escapeHtml(field.cropType || "Não informada")}</span>
                <span>${Number(field.areaHectares).toFixed(2)} ha</span>
                <span>Solo: ${escapeHtml(soil)}</span>
                <span>Plantio: ${escapeHtml(planting)}</span>
                <span>Colheita: ${escapeHtml(harvest)}</span>
                <span>Alertas: ${field.openAlertCount || 0} abertos</span>
            </div>
        </div>`;
  }

  function formatDate(value) {
    const date = new Date(`${value}T12:00:00`);
    return Number.isNaN(date.getTime())
      ? String(value)
      : date.toLocaleDateString("pt-BR");
  }

  function isCoordinate(latitude, longitude) {
    if (latitude === null || latitude === undefined || longitude === null || longitude === undefined) {
      return false;
    }

    if (String(latitude).trim() === "" || String(longitude).trim() === "") {
      return false;
    }

    const lat = Number(latitude);
    const lng = Number(longitude);
    return Number.isFinite(lat)
      && Number.isFinite(lng)
      && lat >= -90
      && lat <= 90
      && lng >= -180
      && lng <= 180;
  }

  function escapeHtml(value) {
    const div = document.createElement("div");
    div.textContent = String(value ?? "");
    return div.innerHTML;
  }

  function renderFallbackMap(container, fallbackFields, fallbackProperties) {
    const palette = {
      Soja: ["#9fcb52", "#4e7a35"],
      Milho: ["#e5c95a", "#a06d24"],
      Algodão: ["#86cbb7", "#397f70"],
      Feijão: ["#d69c73", "#8b5a3c"],
      Reserva: ["#6aaa7a", "#315c43"],
      "Cana-de-açúcar": ["#a6c96a", "#55702f"],
      Amendoim: ["#d9b469", "#87603c"],
      Café: ["#a77b54", "#67462f"],
      Citros: ["#f3bf4f", "#a3651d"],
    };
    const shapes = [
      ["95,54 300,35 314,175 113,190", 0],
      ["325,42 510,70 485,205 330,180", 1],
      ["118,205 312,188 340,335 95,350", 2],
      ["360,218 520,210 548,350 355,340", 3],
      ["70,375 555,365 590,520 48,510", 4],
    ];
    const polygons = fallbackFields
      .slice(0, 5)
      .map((field, index) => {
        const [points, shapeIndex] =
          shapes[index] || shapes[index % shapes.length];
        const colors = palette[field.cropType] || ["#a9c96d", "#486c34"];
        return `<g><polygon points="${points}" fill="${colors[0]}" fill-opacity="0.82" stroke="${colors[1]}" stroke-width="4"><title>${escapeHtml(field.name)} — ${escapeHtml(field.cropType)} — ${Number(field.areaHectares).toFixed(2)} ha</title></polygon><text x="${[205, 420, 220, 448, 310][index] || 300}" y="${[120, 128, 270, 278, 440][index] || 300}" text-anchor="middle" fill="#173c2a" font-size="14" font-weight="700">${escapeHtml(field.name)}</text></g>`;
      })
      .join("");
    const validProperties = fallbackProperties.filter((property) =>
      isCoordinate(property.latitude, property.longitude),
    );
    const longitudes = validProperties.map((property) => Number(property.longitude));
    const latitudes = validProperties.map((property) => Number(property.latitude));
    const minLongitude = Math.min(...longitudes);
    const maxLongitude = Math.max(...longitudes);
    const minLatitude = Math.min(...latitudes);
    const maxLatitude = Math.max(...latitudes);
    const longitudeSpan = maxLongitude - minLongitude;
    const latitudeSpan = maxLatitude - minLatitude;
    const propertyMarkers = validProperties
      .map((property) => {
        const x = 70 + (longitudeSpan
          ? (Number(property.longitude) - minLongitude) / longitudeSpan
          : 0.5) * 500;
        const y = 60 + (latitudeSpan
          ? (maxLatitude - Number(property.latitude)) / latitudeSpan
          : 0.5) * 440;
        return `<g transform="translate(${x} ${y})"><circle r="17" fill="#173c2a" stroke="#fff" stroke-width="3"><title>${escapeHtml(property.name)} — ${escapeHtml(property.city)}, ${escapeHtml(property.state)}</title></circle><text x="0" y="4" text-anchor="middle" fill="#fff" font-size="9" font-weight="800">AV</text></g>`;
      })
      .join("");
    container.innerHTML = `<svg viewBox="0 0 640 560" width="100%" height="100%" role="img" aria-label="Mapa visual da fazenda"><rect width="640" height="560" fill="#edf4e8"/><path d="M40 40H600V520H40Z" fill="#f7faf5" stroke="#b9cbbd" stroke-width="2"/><g stroke="#dbe6dc" stroke-width="1"><path d="M40 120H600M40 200H600M40 280H600M40 360H600M40 440H600M120 40V520M200 40V520M280 40V520M360 40V520M440 40V520M520 40V520"/></g>${polygons}${propertyMarkers}<g transform="translate(520 38)"><circle r="18" fill="#173c2a"/><text x="0" y="5" text-anchor="middle" fill="#fff" font-size="10" font-weight="800">AV</text></g></svg>`;
  }
})();
