(() => {
    const propertySelect = document.getElementById("PropertyId");
    const productSelect = document.getElementById("ProductId");
    const fieldSelect = document.getElementById("FieldId");
    const lotSelect = document.getElementById("StockLotId");
    const tractorSelect = document.getElementById("TractorId");
    const implementSelect = document.getElementById("ImplementId");
    if (!propertySelect || !productSelect || !fieldSelect || !lotSelect) {
        return;
    }

    function filterOptions(select, propertyId, productId) {
        for (const option of select.options) {
            if (!option.value) {
                option.hidden = false;
                continue;
            }

            const matchesProperty = !propertyId
                || option.dataset.propertyId === propertyId;
            const matchesProduct = !productId
                || option.dataset.productId === productId;
            option.hidden = !matchesProperty || !matchesProduct;
        }

        if (select.selectedOptions.length
            && select.selectedOptions[0].hidden) {
            select.value = "";
        }
    }

    function refreshOptions() {
        const propertyId = propertySelect.value;
        const productId = productSelect.value;
        filterOptions(fieldSelect, propertyId, null);
        filterOptions(lotSelect, propertyId, productId);
        if (tractorSelect) {
            filterOptions(tractorSelect, propertyId, null);
        }
        if (implementSelect) {
            filterOptions(implementSelect, propertyId, null);
        }
    }

    propertySelect.addEventListener("change", refreshOptions);
    productSelect.addEventListener("change", refreshOptions);
    refreshOptions();
})();
