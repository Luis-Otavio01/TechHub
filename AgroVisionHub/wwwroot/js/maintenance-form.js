(() => {
    const equipmentSelect = document.getElementById("maintenance-equipment");
    const hourMeterInput = document.getElementById("maintenance-hour-meter");
    if (!equipmentSelect || !hourMeterInput) {
        return;
    }

    const updateHourMeter = () => {
        const selectedOption = equipmentSelect.selectedOptions[0];
        const isTractor = selectedOption?.dataset.kind === "1";
        hourMeterInput.disabled = !isTractor;
        if (!isTractor) {
            hourMeterInput.value = "";
        }
    };

    equipmentSelect.addEventListener("change", updateHourMeter);
    updateHourMeter();
})();
