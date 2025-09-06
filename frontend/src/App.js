import React, { useState } from 'react';
import MapComponent from './components/MapComponent';
import { Menubar } from 'primereact/menubar';
import { Button } from 'primereact/button';

export default function App() {
    const [mode, setMode] = useState(null);
    const [showList, setShowList] = useState(false);

    const startMode = (selectedMode) => setMode(selectedMode);
    const endMode = () => setMode(null);
    const toggleList = () => setShowList(prev => !prev);

    const items = [
        {
            label: 'Çizim Ekle',
            items: [
                { label: 'Point', command: () => startMode('Point') },
                { label: 'LineString', command: () => startMode('LineString') },
                { label: 'Polygon', command: () => startMode('Polygon') },
            ],
        },
    ];

    const endButtons = (
        <div style={{ display: 'flex', gap: '8px' }}>
            <Button label="Get List" onClick={toggleList} className="p-button-outlined" />
            <Button label="Çizimi Bitir" onClick={endMode} className="p-button-success" />
        </div>
    );

    return (
        <React.Fragment>
            <Menubar model={items} end={endButtons} />
            <MapComponent
                mode={mode}
                onDrawEnd={endMode}
                showList={showList}
                onToggleList={toggleList}
            />
        </React.Fragment>
    );
}
