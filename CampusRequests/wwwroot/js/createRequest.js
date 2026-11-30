import { BuildingMap } from './map.js';

const selectedBuilding = document.querySelector('#selectedBuilding');

const buildingMap = new BuildingMap((id, name) => {
  selectedBuilding.textContent = `Selected: ${name} (Building_I ${id})`;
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

//will load the cateogry from the API
async function loadCategories() {
    const response = await fetch('/api/categories');

    if (!response.ok) {
        throw new Error("categories were not loaded, try again");
    }

    const categories = await response.json();
    categories.forEach(category => {
        const option = document.createElement('option');

        option.value = category.id;
        option.textContent = category.name;
        document.querySelector('#category').appendChild(option);
    })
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
             document.querySelector('#buildingId').value = building.Building_I;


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


//Test to load the buildings, kinda self explanatory
loadBuildings().then(data => {
    buildings = data;
});
loadCategories();


//Should submit it to app.db
document.querySelector('#createRequestForm').addEventListener('submit', async (event) => {event.preventDefault();


    const form = event.target;

    const request = {
        description: form.elements['description'].value,
        room: form.elements['room'].value,
        buildingId: Number(document.querySelector('#buildingId').value),
        categoryId: Number(form.elements['categoryId'].value)
    };

    const response = await fetch('/api/requests', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(request)
    });

    if (response.ok) {
        form.reset();

        document.querySelector('#buildingId').value = '';
        selectedBuilding.textContent = 'No building selected';
        document.querySelector('#submitMessage').textContent = "Request submitted successfully!";
    } 
    else {
        document.querySelector('#submitMessage').textContent = "Error submitting request, try again";
    }

    
});