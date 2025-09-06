// src/components/MapComponent.jsx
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

export default function MapComponent({ isPointMode, onDrawEnd }) {
  const mapRef = useRef(null);
  const mapObjRef = useRef(null);
  const vectorSrcRef = useRef(new VectorSource());
  const drawRef = useRef(null);

  const [dialogVisible, setDialogVisible] = useState(false);
  const [tempFeature, setTempFeature] = useState(null);
  const [name, setName] = useState('');

  // Haritayı başlat
  useEffect(() => {
    if (mapObjRef.current) return;

    const vectorLayer = new VectorLayer({ source: vectorSrcRef.current });

    const map = new Map({
      target: mapRef.current,
      layers: [
        new TileLayer({ source: new OSM() }),
        vectorLayer
      ],
      view: new View({
        center: fromLonLat([35, 39]), // Türkiye koordinatı
        zoom: 6
      }),
    });

    mapObjRef.current = map;
    loadExistingPoints();
  }, []);

  // Mevcut noktaları yükle
  const loadExistingPoints = async () => {
    try {
      const res = await api.get('/api/Point/GetAll');
      const data = res.data?.data || res.data?.Data || [];
      const wkt = new WKT();

      data.forEach(item => {
        if (!item?.wkt && !item?.WKT) return;
        const feature = wkt.readFeature(item.wkt ?? item.WKT, {
          dataProjection: 'EPSG:4326',
          featureProjection: 'EPSG:3857'
        });
        feature.set('name', item.name ?? item.Name ?? '');
        vectorSrcRef.current.addFeature(feature);
      });
    } catch (err) {
      console.error('GetAll hata:', err);
      alert('Mevcut noktalar yüklenirken hata oluştu.');
    }
  };

  // Point modu açıldığında draw ekle
  useEffect(() => {
    const map = mapObjRef.current;
    if (!map) return;

    // Önce eski draw varsa kaldır
    if (drawRef.current) {
      map.removeInteraction(drawRef.current);
      drawRef.current = null;
    }

    if (isPointMode) {
      const draw = new Draw({ source: vectorSrcRef.current, type: 'Point' });
      draw.on('drawend', evt => {
        const feature = evt.feature;
        setTempFeature(feature);
        setName('');
        setDialogVisible(true);

        if (onDrawEnd) onDrawEnd();
      });

      map.addInteraction(draw);
      drawRef.current = draw;
    }
  }, [isPointMode, onDrawEnd]);

  // Kaydet
  const handleSave = async () => {
    if (!tempFeature) return;
    try {
      const wkt = new WKT();
      const wktText = wkt.writeFeature(tempFeature, {
        dataProjection: 'EPSG:4326',
        featureProjection: mapObjRef.current.getView().getProjection()
      });

      const payload = { name: name || 'No Name', wkt: wktText, type: 'Point' };
      await api.post('/api/Point/Add', payload);

      tempFeature.set('name', payload.name);
      setDialogVisible(false);
      setTempFeature(null);
      setName('');
      alert('Kayıt başarıyla eklendi.');
    } catch (err) {
      console.error('Add hata:', err);
      alert('Kaydetme sırasında hata oluştu.');
      if (tempFeature) vectorSrcRef.current.removeFeature(tempFeature);
      setTempFeature(null);
      setDialogVisible(false);
    }
  };

  // İptal
  const handleCancel = () => {
    if (tempFeature) vectorSrcRef.current.removeFeature(tempFeature);
    setTempFeature(null);
    setDialogVisible(false);
  };

  return (
    <>
      <div ref={mapRef} style={{ width: '100%', height: 'calc(100vh - 56px)' }} />

      <Dialog
        header="Yeni Nokta"
        visible={dialogVisible}
        style={{ width: '400px' }}
        modal
        onHide={handleCancel}
        footer={
          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '8px' }}>
            <Button label="İptal" onClick={handleCancel} className="p-button-text" />
            <Button label="Kaydet" onClick={handleSave} />
          </div>
        }
      >
        <div>
          <span className="p-float-label">
            <InputText id="name" value={name} onChange={(e) => setName(e.target.value)} />
            <label htmlFor="name">Name</label>
          </span>
        </div>
      </Dialog>
    </>
  );
}
