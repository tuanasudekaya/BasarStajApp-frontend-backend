import React, { useEffect, useRef, useState } from 'react';
import 'ol/ol.css';
import { Map, View } from 'ol';
import { fromLonLat } from 'ol/proj';
import TileLayer from 'ol/layer/Tile';
import OSM from 'ol/source/OSM';
import VectorLayer from 'ol/layer/Vector';
import VectorSource from 'ol/source/Vector';
import Draw from 'ol/interaction/Draw';
import WKT from 'ol/format/WKT';
import { api } from '../api/client';
import { Dialog } from 'primereact/dialog';
import { InputText } from 'primereact/inputtext';
import { Button } from 'primereact/button';
import { DataTable } from 'primereact/datatable';
import { Column } from 'primereact/column';
import { Style, Stroke, Fill, Icon } from 'ol/style';
import { Translate, Modify } from 'ol/interaction';
import Collection from 'ol/Collection';

export default function MapComponent({ mode, showList, onToggleList }) {
    const mapRef = useRef(null);
    const mapObjRef = useRef(null);
    const vectorSrcRef = useRef(new VectorSource());
    const drawRef = useRef(null);
    const popupRef = useRef(null);

    const [dialogVisible, setDialogVisible] = useState(false);
    const [tempFeature, setTempFeature] = useState(null);
    const [name, setName] = useState('');
    const [featuresList, setFeaturesList] = useState([]);
    const [searchTerm, setSearchTerm] = useState('');
    const [editDialogVisible, setEditDialogVisible] = useState(false);
    const [editFeature, setEditFeature] = useState(null);
    const [editName, setEditName] = useState('');
    const [editWkt, setEditWkt] = useState('');
    const [currentPopupFeature, setCurrentPopupFeature] = useState(null);

    const translateRef = useRef(null);
    const modifyRef = useRef(null);

    const getFeatureStyle = (feature) => {
        const type = feature.getGeometry().getType();
        if (type === 'Point') {
            return new Style({
                image: new Icon({ src: '/icons/bluelocation.png', scale: 0.08, anchor: [0.5, 1] })
            });
        } else if (type === 'LineString') {
            return new Style({
                stroke: new Stroke({ color: 'green', width: 3 }),
                image: new Icon({ src: '/icons/greenlocation.png', scale: 0.08, anchor: [0.5, 1] })
            });
        } else if (type === 'Polygon') {
            return new Style({
                stroke: new Stroke({ color: 'orange', width: 2 }),
                fill: new Fill({ color: 'rgba(255,165,0,0.3)' }),
                image: new Icon({ src: '/icons/orangelocation.png', scale: 0.08, anchor: [0.5, 1] })
            });
        }
        return null;
    };

    useEffect(() => {
        if (mapObjRef.current) return;
        const vectorLayer = new VectorLayer({ source: vectorSrcRef.current });
        const map = new Map({
            target: mapRef.current,
            layers: [new TileLayer({ source: new OSM() }), vectorLayer],
            view: new View({ center: fromLonLat([35, 39]), zoom: 6 }),
        });
        mapObjRef.current = map;

        map.on('singleclick', (evt) => {
            const feature = map.forEachFeatureAtPixel(evt.pixel, f => f);
            if (feature) {
                setCurrentPopupFeature(feature);
                showFeaturePopup(feature, evt.pixel);
            } else if (popupRef.current) {
                popupRef.current.style.display = 'none';
                setCurrentPopupFeature(null);
            }
        });

        loadExistingFeatures();
    }, []);

    const loadExistingFeatures = async () => {
        try {
            const res = await api.get('https://localhost:7006/api/Point/GetAll');
            const data = res.data?.data || res.data?.Data || [];
            const wktFormat = new WKT();
            const tempList = [];

            data.forEach(item => {
                const wktText = item.wkt ?? item.WKT;
                if (!wktText) return;
                let feature;
                try { feature = wktFormat.readFeature(wktText, { featureProjection: 'EPSG:3857' }); }
                catch { return; }

                feature.set('name', item.name ?? item.Name ?? '');
                feature.set('id', item.id ?? item.Id ?? 0);
                feature.set('type', item.type ?? item.Type ?? '');
                feature.set('WKT', wktText);
                feature.setStyle(getFeatureStyle(feature));
                vectorSrcRef.current.addFeature(feature);

                tempList.push({ id: feature.get('id'), name: feature.get('name'), type: feature.get('type'), WKT: wktText, feature });
            });

            setFeaturesList(tempList);
        } catch (err) {
            console.error('GetAll hata:', err);
            alert('Mevcut kayıtlar yüklenirken hata oluştu.');
        }
    };

    useEffect(() => {
        const map = mapObjRef.current;
        if (!map) return;
        if (drawRef.current) { map.removeInteraction(drawRef.current); drawRef.current = null; }
        if (mode) {
            const draw = new Draw({ source: vectorSrcRef.current, type: mode });
            draw.on('drawend', evt => { setTempFeature(evt.feature); setName(''); setDialogVisible(true); });
            map.addInteraction(draw);
            drawRef.current = draw;
        }
    }, [mode]);

    const handleSave = async () => {
        if (!tempFeature) return;
        try {
            const wkt = new WKT();
            const wktText = wkt.writeFeature(tempFeature, { dataProjection: 'EPSG:4326', featureProjection: 'EPSG:4326' });
            const payload = { name: name || 'No Name', WKT: wktText, Type: tempFeature.getGeometry().getType() };
            const res = await api.post('/api/Point/Add', payload);

            tempFeature.set('name', payload.name);
            tempFeature.set('id', res.data.data.id);
            tempFeature.set('type', payload.Type);
            tempFeature.set('WKT', wktText);
            tempFeature.setStyle(getFeatureStyle(tempFeature));

            setFeaturesList(prev => [...prev, { id: res.data.data.id, name: payload.name, type: payload.Type, WKT: wktText, feature: tempFeature }]);
            setDialogVisible(false); setTempFeature(null); setName('');
        } catch (err) {
            console.error('Add hata:', err);
            alert('Kaydetme sırasında hata oluştu.');
            if (tempFeature) vectorSrcRef.current.removeFeature(tempFeature);
            setTempFeature(null); setDialogVisible(false);
        }
    };

    const handleCancel = () => {
        if (tempFeature) vectorSrcRef.current.removeFeature(tempFeature);
        setTempFeature(null); setDialogVisible(false);
    };

    const showFeaturePopup = (feature, pixel) => {
        if (!popupRef.current) return;
        const type = feature.get('type');
        let bgColor = 'rgba(255,255,255,0.9)';
        if (type === 'Point') bgColor = 'rgba(0,123,255,0.85)';
        else if (type === 'LineString') bgColor = 'rgba(40,167,69,0.85)';
        else if (type === 'Polygon') bgColor = 'rgba(255,165,0,0.85)';

        let pointCount = 0; let lineCount = 0;
        if (type === 'Polygon') {
            const polygonGeom = feature.getGeometry();
            const allFeatures = vectorSrcRef.current.getFeatures();
            allFeatures.forEach(f => {
                if (f === feature) return;
                const geom = f.getGeometry(); if (!geom) return;
                if (geom.getType() === 'Point' && polygonGeom.intersectsCoordinate(geom.getCoordinates())) pointCount++;
                if (geom.getType() === 'LineString' && polygonGeom.intersectsExtent(geom.getExtent())) lineCount++;
            });
        }

        popupRef.current.style.backgroundColor = bgColor;
        document.getElementById('popup-id').innerText = feature.get('id');
        document.getElementById('popup-name').innerText = feature.get('name');
        document.getElementById('popup-wkt').innerText = feature.get('WKT') || '';

        const extraDiv = document.getElementById('popup-extra');
        if (extraDiv) extraDiv.innerHTML = type === 'Polygon' ? `<p style="margin:4px 0"><strong>İçindeki Point Sayısı:</strong> ${pointCount}</p><p style="margin:4px 0"><strong>İçindeki LineString Sayısı:</strong> ${lineCount}</p>` : '';

        popupRef.current.style.left = `${pixel[0] + 10}px`;
        popupRef.current.style.top = `${pixel[1] + 10}px`;
        popupRef.current.style.display = 'block';
    };

    const showOnMap = (feature) => {
        const map = mapObjRef.current;
        if (!map) return;
        const geom = feature.getGeometry();
        if (!geom || geom.getExtent().every(v => isNaN(v))) { alert('Feature geometrisi boş, haritada gösterilemiyor.'); return; }
        map.getView().fit(geom.getExtent(), { padding: [50, 50, 50, 50], maxZoom: 12 });
    };

    const handleDelete = async (featureData) => {
        if (!window.confirm('Bu kaydı silmek istediğinize emin misiniz?')) return;
        try {
            await api.delete(`/api/Point/Delete/${featureData.id}`);
            vectorSrcRef.current.removeFeature(featureData.feature);
            setFeaturesList(prev => prev.filter(f => f.id !== featureData.id));
            if (popupRef.current) popupRef.current.style.display = 'none';
        } catch (err) {
            console.error('Delete hata:', err);
            alert('Silme sırasında hata oluştu.');
        }
    };

    const handleUpdate = async () => {
        if (!editFeature) return;
        try {
            const payload = { id: editFeature.get('id'), name: editName, WKT: editWkt, Type: editFeature.get('type') };
            await api.put(`/api/Point/Update/${payload.id}`, payload);

            editFeature.set('name', editName);
            editFeature.set('WKT', editWkt);
            setFeaturesList(prev => prev.map(f => f.id === payload.id ? { ...f, name: editName, WKT: editWkt, feature: editFeature } : f));
            setEditDialogVisible(false);
            alert('Güncelleme başarılı!');

            // 🎯 Translate ve Modify etkileşimi ekle
            const map = mapObjRef.current;
            if (!map) return;

            if (translateRef.current) map.removeInteraction(translateRef.current);
            const translate = new Translate({ features: new Collection([editFeature]) });
            translate.on('translateend', (evt) => updateFeatureWkt(evt.features.item(0)));
            map.addInteraction(translate);
            translateRef.current = translate;

            if (modifyRef.current) map.removeInteraction(modifyRef.current);
            const modify = new Modify({ features: new Collection([editFeature]) });
            modify.on('modifyend', (evt) => updateFeatureWkt(evt.features.item(0)));
            map.addInteraction(modify);
            modifyRef.current = modify;

        } catch (err) { console.error('Update hata:', err); alert('Güncelleme sırasında hata oluştu.'); }
    };

    const updateFeatureWkt = (feature) => {
        const wktFormat = new WKT();
        const wktText = wktFormat.writeFeature(feature, { dataProjection: 'EPSG:4326', featureProjection: 'EPSG:3857' });
        feature.set('WKT', wktText);

        setFeaturesList(prev => prev.map(f => f.id === feature.get('id') ? { ...f, WKT: wktText, feature } : f));
        if (popupRef.current) document.getElementById('popup-wkt').innerText = wktText;
    };

    const handleSearch = () => {
        const term = searchTerm.toLowerCase();
        const filtered = featuresList.map(f => ({ ...f, visible: f.name.toLowerCase().includes(term) || f.type.toLowerCase().includes(term) || f.id.toString().includes(term) }));
        vectorSrcRef.current.getFeatures().forEach(feature => {
            const f = filtered.find(fl => fl.id === feature.get('id'));
            feature.setStyle(f && f.visible ? getFeatureStyle(feature) : null);
        });
        setFeaturesList(filtered);
    };

    return (
        <div style={{ width: '100%', height: '100vh', position: 'relative' }}>
            {showList && (
                <Dialog header="Kayıtlar" visible={showList} onHide={onToggleList} style={{ width: '650px' }}>
                    <div style={{ marginBottom: '12px' }}>
                        <span className="p-float-label">
                            <InputText value={searchTerm} onChange={e => setSearchTerm(e.target.value)} />
                            <label>Arama (ID, Name, Type)</label>
                        </span>
                    </div>
                    <DataTable value={featuresList.filter(f => {
                        const term = searchTerm.toLowerCase();
                        return f.name.toLowerCase().includes(term) || f.type.toLowerCase().includes(term) || f.id.toString().includes(term);
                    })} scrollable scrollHeight="400px">
                        <Column field="id" header="ID" style={{ width: '60px' }} />
                        <Column field="name" header="Name" />
                        <Column field="type" header="Type" />
                        <Column header="Actions" body={rowData => (
                            <div style={{ display: 'flex', gap: '5px', flexWrap: 'wrap' }}>
                                <Button label="Haritada Göster" onClick={() => showOnMap(rowData.feature)} className="p-button-secondary" />
                                <Button label="Delete" className="p-button-danger" onClick={() => handleDelete(rowData)} />
                            </div>
                        )} />
                    </DataTable>
                </Dialog>
            )}

            <div ref={mapRef} style={{ width: '100%', height: '100%' }}></div>

            <Dialog header="Yeni Öğe" visible={dialogVisible} style={{ width: '400px' }} modal onHide={handleCancel}
                footer={<div style={{ display: 'flex', justifyContent: 'flex-end', gap: '8px' }}>
                    <Button label="İptal" onClick={handleCancel} className="p-button-text" />
                    <Button label="Kaydet" onClick={handleSave} />
                </div>}>
                <div>
                    <span className="p-float-label">
                        <InputText id="name" value={name} onChange={e => setName(e.target.value)} />
                        <label htmlFor="name">Name</label>
                    </span>
                </div>
            </Dialog>

            <div ref={popupRef} style={{
                position: 'absolute', padding: '12px 16px', border: '1px solid #ccc', borderRadius: '8px', minWidth: '220px',
                display: 'none', zIndex: 1000, boxShadow: '0 4px 12px rgba(0,0,0,0.15)', fontFamily: 'Arial, sans-serif'
            }}>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '8px' }}>
                    <strong>Öğe Bilgisi</strong>
                    <button onClick={() => { if (popupRef.current) popupRef.current.style.display = 'none'; setCurrentPopupFeature(null); }}
                        style={{ background: 'transparent', border: 'none', fontWeight: 'bold', cursor: 'pointer', fontSize: '16px', lineHeight: '1' }}>×</button>
                </div>
                <p style={{ margin: '4px 0' }}><strong>ID:</strong> <span id="popup-id"></span></p>
                <p style={{ margin: '4px 0' }}><strong>Name:</strong> <span id="popup-name"></span></p>
                <p style={{ margin: '4px 0', wordBreak: 'break-all' }}><strong>WKT:</strong> <span id="popup-wkt"></span></p>
                <div id="popup-extra"></div>
                <button onClick={() => {
                    if (!currentPopupFeature) return;
                    setEditFeature(currentPopupFeature);
                    setEditName(currentPopupFeature.get('name'));
                    setEditWkt(currentPopupFeature.get('WKT'));
                    setEditDialogVisible(true);
                }} style={{ marginTop: '8px', padding: '6px 12px', backgroundColor: '#007bff', color: '#fff', border: 'none', borderRadius: '4px', cursor: 'pointer' }}>Güncelle</button>
            </div>

            <Dialog header="Öğe Güncelle" visible={editDialogVisible} style={{ width: '400px' }} modal
                onHide={() => setEditDialogVisible(false)}
                footer={<div style={{ display: 'flex', justifyContent: 'flex-end', gap: '8px' }}>
                    <Button label="İptal" onClick={() => setEditDialogVisible(false)} className="p-button-text" />
                    <Button label="Kaydet" onClick={handleUpdate} />
                </div>}>
                <div>
                    <span className="p-float-label" style={{ marginBottom: '1rem' }}>
                        <InputText value={editName} onChange={(e) => setEditName(e.target.value)} />
                        <label>Name</label>
                    </span>
                    <span className="p-float-label">
                        <InputText value={editWkt} onChange={(e) => setEditWkt(e.target.value)} />
                        <label>WKT</label>
                    </span>
                </div>
            </Dialog>
        </div>
    );
}
