import { BuildingMap } from './map.js';

const selectedBuilding = document.querySelector('#selectedBuilding');

const buildingMap = new BuildingMap((id, name) => {
  selectedBuilding.textContent = `Selected: ${name} (Building_I ${id})`;
});

if (!buildingMap.start('map')) {
  selectedBuilding.textContent = 'The map is not working. Use the search box.';
}