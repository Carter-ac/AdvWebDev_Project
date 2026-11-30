import { BuildingMap } from './map.js';

const selectedBuilding = document.querySelector('#selectedBuilding');

const buildingMap = new BuildingMap((id, name) => {
  selectedBuilding.textContent = `Selected: ${name} (Building_I ${id})`;
});

if (!buildingMap.start('map')) {
  selectedBuilding.textContent = 'The map is not working. Use the search box.';
}

//search box
const buildingSearch = document.querySelector("#buildingSearch");
const buildingResults = document.querySelector("#buildingResults");
let buildings = [];


//takes the data from the JSON file for the list
async function loadBuildings() {
    const response = await fetch('/data/buildings.json');

    if (!response.ok) {
        throw new Error("Buildings could not be loaded. Whoops");
        
    }
    const data = await response.json();
    return data.features.map(feature => feature.attributes);
}

//Search feature
function showBuildingResults() {
    const search = buildingSearch.value.toLowerCase();

    buildingResults.innerHTML = "";

    const results = buildings.filter(building =>
        building.Building_N.toLowerCase().includes(search)
    );

    results.forEach(building => {
        const option = document.createElement('div');

        option.textContent = building.Building_N;
        option.classList.add('building-option');

        option.addEventListener('click', () => {
            buildingSearch.value = building.Building_N;

            selectedBuilding.textContent =
                `Selected: ${building.Building_N} (Building_I ${building.Building_I})`;

            buildingMap.selectBuilding(building.Building_I);

            buildingResults.style.display = 'none';
        });

        buildingResults.appendChild(option);
    });

    buildingResults.style.display =
        results.length > 0 ? 'block' : 'none';
}

buildingSearch.addEventListener('input', showBuildingResults);
buildingSearch.addEventListener('focus', showBuildingResults);


//Load buildings
loadBuildings().then(data => {
    buildings = data;
});