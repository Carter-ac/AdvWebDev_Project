/**
 * The JS for the ARCGIS map for the create request.
 */

const LAYER_URL = 'https://services5.arcgis.com/ZYK688A64hFRZ5yX/arcgis/rest/services/Building_Footprints/FeatureServer/0';


class BuildingMap {
    #view;
    #layer;
    #layerView;
    #highlightHandle;
    #buildingSelected;


    //Stores a building that is clicked for later
    constructor(buildingSelected) {
        this.#buildingSelected = buildingSelected;
    }

    //Holds id of the map
    start(containerId) {
        if (typeof require !== 'function') {
            return false;
        }
        //This is needed for the ARCGis code. Needed because if the user can't access the arcgis, it will put the search list instead since it needs internet connection in order to connect.

        //Needed from ArcGIS, should load the buildings from the Layer URL
        require(['esri/Map', 'esri/views/MapView', 'esri/layers/FeatureLayer'],
            (Map, MapView, FeatureLayer) => {
                this.#layer = new FeatureLayer({
                    url: LAYER_URL,
                    outFields: ['Building_I', 'Building_N'],
                    popupEnabled: false
                });

                //Creates the map in the DIV with the containerID
                this.#view = new MapView({
                    container: containerId,
                    center: [-82.368556, 36.302722], //Taken from the arcgis map by right clicking and taking the X Y coords
                    zoom: 15,
                    map: new Map({ basemap: 'streets-vector', layers: [this.#layer] })
                });

                //To highlight a building it needs the layer view
                this.#view.whenLayerView(this.#layer).then((layerView) => {
                    this.#layerView = layerView;
                });

                //Does the clicks for the map.
                //HitTest finds what is under the click
                //https://developers.arcgis.com/javascript/latest/sample-code/map-component-hittest/
                this.#view.on('click', (event) => {
                    this.#view.hitTest(event, { include: [this.#layer] }).then((response) => {
                        const hit = response.results[0];
                        if (!hit) {
                            return;
                        }
                        this.highlight(hit.graphic);
                        const attributes = hit.graphic.attributes;
                        this.#buildingSelected(attributes.Building_I, attributes.Building_N);
                        this.#view.goTo(hit.graphic.geometry.extent.expand(1.5)); //Should zoom in?
                    });
                });
            }
        );

        return true;
    }

    //Highlights one building and clears the previous highlight
    highlight(feature) {
        this.#highlightHandle?.remove();
        this.#highlightHandle = this.#layerView?.highlight(feature);
    }

    selectBuilding(buildingI) {
    if (!this.#view || !this.#layer) {
        return;
    }

    this.#layer.queryFeatures({
        where: `Building_I = ${buildingI}`,
        returnGeometry: true,
        outFields: ['Building_I', 'Building_N']
    }).then((results) => {
        if (results.features.length === 0) {
            console.log("Building not found.");
            return;
        }

        const feature = results.features[0];

        this.#view.goTo(feature.geometry.extent.expand(5));
    });
}

}



export { BuildingMap };