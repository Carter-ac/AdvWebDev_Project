import { BuildingMap } from './map.js';

const selectedBuilding = document.querySelector('#selectedBuilding');

const buildingMap = new BuildingMap((id, name) => {
  selectedBuilding.textContent = `Selected: ${name} (Building_I ${id})`;
  selectedBuilding.textContent = `Selected: ${name} (Building_I ${id})`;
});

if (!buildingMap.start('map')) {
  selectedBuilding.textContent = 'The map is not working. Use the search box.';
}

// Search box
const buildingSearch = document.querySelector("#buildingSearch");
const buildingResults = document.querySelector("#buildingResults");
let buildings = [];


// Loads buildings from the API for the search box.
async function loadBuildings() {
    const response = await fetch('/data/buildings.json');

    if (!response.ok) {
        throw new Error("Buildings could not be loaded. Whoops");
        
    }
    const data = await response.json();
    return data.features.map(feature => feature.attributes);
}

// Loads categories from the API into the category dropdown.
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

// Loads tags from the API as checkboxes
async function loadTags() {
    const response = await fetch("/api/tags");

    if (!response.ok) {
        throw new Error("tags did not load")
    }
    const tags = await response.json();
    const tagOptions = document.querySelector("#tagOptions");

    tags.forEach(tag => {
        const label = document.createElement("label");
        const checkbox = document.createElement("input");

        checkbox.type = "checkbox";
        checkbox.name = "tagIds";
        checkbox.value = tag.id;

        label.appendChild(checkbox);
        label.append(` ${tag.name}`);
        tagOptions.appendChild(label);
        tagOptions.appendChild(document.createElement('br'));
    })
}

// Shows building matches under the search box.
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

// The list would never close once clicked on, this should watch and make sure it closes if you click off it if since it blocks the map
document.addEventListener('click', (event) => {
    if (!event.target.closest('#buildingSearch') && !event.target.closest('#buildingResults')) {
        buildingResults.style.display = 'none';
    }
});


// Test to load the buildings, kinda self explanatory
loadBuildings().then(data => {
    buildings = data;
});
loadCategories();
loadTags();















//Should submit it to app.db
document.querySelector('#createRequestForm').addEventListener('submit', async (event) => {event.preventDefault();


    const form = event.target;

    const request = {
        description: form.elements['description'].value,
        room: form.elements['room'].value,
        buildingId: Number(document.querySelector('#buildingId').value),
        categoryId: Number(form.elements['categoryId'].value),
        tagIds: Array.from(document.querySelectorAll('input[name="tagIds"]:checked')).map(tag => Number(tag.value))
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