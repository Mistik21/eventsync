import { useRef, useState } from "react";
import { changeCached, message, refresh, write } from "./api";
import { eventIdPattern } from "./navigation";
import { Back, invalid, Modal } from "./ui";
import "../../wwwroot/css/photos.css";

function photoKey(src, eventId) {
    // The event response provides signed URLs. Their path ends with the stored object key.
    const prefix = `events/${eventId}/covers/`;
    try {
        const path = decodeURIComponent(new URL(src).pathname);
        const start = path.lastIndexOf(`/${prefix}`);
        if (start === -1) return null;
        const file = path.slice(start + prefix.length + 1);
        return file.endsWith(".jpg") && eventIdPattern.test(file.slice(0, -4)) ? prefix + file : null;
    } catch {
        return null;
    }
}

async function encodePhoto(file) {
    const preview = URL.createObjectURL(file);
    try {
        const image = new Image();
        image.src = preview;
        await image.decode();

        const scale = Math.min(1, 1600 / Math.max(image.naturalWidth, image.naturalHeight));
        const canvas = document.createElement("canvas");
        canvas.width = Math.max(1, Math.round(image.naturalWidth * scale));
        canvas.height = Math.max(1, Math.round(image.naturalHeight * scale));
        const context = canvas.getContext("2d", { alpha: false });
        context.fillStyle = "white";
        context.fillRect(0, 0, canvas.width, canvas.height);
        context.drawImage(image, 0, 0, canvas.width, canvas.height);
        return canvas.toDataURL("image/jpeg", 0.84);
    } catch {
        throw invalid("Не удалось открыть изображение. Выберите другое фото.");
    } finally {
        URL.revokeObjectURL(preview);
    }
}

function PhotoImage({ src, alt, loading }) {
    const [failed, setFailed] = useState(null);
    if (failed === src) return <span className="photos-unavailable">Фото недоступно</span>;
    return <img src={src} alt={alt} loading={loading} decoding="async" referrerPolicy="no-referrer" onError={() => setFailed(src)} />;
}

export default function Photos({ event, url, path }) {
    const picker = useRef(null);
    const [selected, setSelected] = useState(null);
    const [confirmDelete, setConfirmDelete] = useState(false);
    const [operation, setOperation] = useState(null);
    const [error, setError] = useState("");
    const photos = (event.imageEventUrls ?? []).map(src => {
        const key = photoKey(src, event.id);
        return { src, key, id: key ?? src };
    });
    const index = photos.findIndex(photo => photo.id === selected);
    const current = photos[index];
    const uploading = operation === "upload";
    const deleting = operation === "delete";
    const canManage = event.isParticipant;

    async function addPhoto(change) {
        const file = change.currentTarget.files[0];
        change.currentTarget.value = "";
        if (!file || operation) return;
        setOperation("upload");
        setError("");
        try {
            const imageData = await encodePhoto(file);
            const response = await write(`${url}/images`, "POST", { imageData });
            const { imageUrl } = await response.json();
            changeCached(url, previous => previous && ({
                ...previous, imageEventUrls: [...(previous.imageEventUrls ?? []), imageUrl],
            }));
        } catch (error) {
            setError(error.validation ?? message(error, "Не удалось добавить фото."));
        } finally {
            void refresh(url, true);
            setOperation(null);
        }
    }

    function showPhoto(photo) {
        setSelected(photo.id);
        setConfirmDelete(false);
        setError("");
        void refresh(url);
    }

    function closePhoto() {
        setSelected(null);
        setConfirmDelete(false);
        setError("");
    }

    async function removePhoto() {
        if (!current?.key || operation) return;
        setOperation("delete");
        setError("");
        try {
            await write(`${url}/images`, "DELETE", { imageKey: current.key });
            changeCached(url, previous => previous && ({
                ...previous,
                imageEventUrls: (previous.imageEventUrls ?? []).filter(src => photoKey(src, event.id) !== current.key),
            }));
            closePhoto();
        } catch (error) {
            setError(message(error, "Не удалось удалить фото."));
        } finally {
            void refresh(url, true);
            setOperation(null);
        }
    }

    const addButton = canManage && <button className="photos-add" type="button" aria-label={uploading ? undefined : "Добавить фото"} disabled={Boolean(operation)} onClick={() => picker.current.click()}>
        {uploading ? "Загружаем…" : "Добавить"}
    </button>;

    return <main className="event-screen photos-screen">
        <header className="photos-header"><Back to={path} className="photos-back" /><h1>Фото</h1></header>
        {canManage && <input ref={picker} type="file" accept="image/*" aria-label="Выбрать фото" hidden onChange={addPhoto} />}
        {photos.length === 0 ? <section className="photos-empty">
            <span className="photos-empty-icon" aria-hidden="true" />
            <h2>Фото нет</h2>
            {canManage && <p>Поделитесь своими фото первым!</p>}
            {addButton}
        </section> : <>
            <div className="photos-grid">
                {photos.map((photo, position) => <button key={photo.id} type="button" className="photos-thumbnail" aria-label={`Открыть фото ${position + 1}`} disabled={uploading} onClick={() => showPhoto(photo)}>
                    <PhotoImage src={photo.src} alt="" loading="lazy" />
                </button>)}
            </div>
            {addButton}
        </>}
        {uploading && <span className="photos-announcement" role="status">Загружаем фото</span>}
        {error && !current && <p className="photos-error" role="alert">{error}</p>}
        {current && <Modal title="Просмотр фото" className="photos-viewer" onClose={closePhoto} busy={deleting}>
            <div className="photos-viewer-header">
                <h2>Фото {index + 1} из {photos.length}</h2>
                <button type="button" className="photos-icon-button" aria-label="Закрыть фото" disabled={deleting} onClick={closePhoto}>×</button>
            </div>
            <div className="photos-viewer-image"><PhotoImage src={current.src} alt={`Фото события ${index + 1}`} /></div>
            {confirmDelete ? <div className="photos-confirm">
                <p>Удалить это фото?</p>
                {error && <p className="photos-error" role="alert">{error}</p>}
                <div className="photos-confirm-actions">
                    <button type="button" disabled={deleting} onClick={() => { setConfirmDelete(false); setError(""); }}>Отмена</button>
                    <button type="button" className="photos-delete" disabled={deleting} onClick={removePhoto}>{deleting ? "Удаляем…" : "Удалить"}</button>
                </div>
            </div> : <footer className="photos-viewer-actions">
                {photos.length > 1 && <div className="photos-pagination">
                    <button type="button" className="photos-icon-button" aria-label="Предыдущее фото" disabled={index === 0} onClick={() => showPhoto(photos[index - 1])}>‹</button>
                    <button type="button" className="photos-icon-button" aria-label="Следующее фото" disabled={index === photos.length - 1} onClick={() => showPhoto(photos[index + 1])}>›</button>
                </div>}
                {canManage && current.key && <button type="button" className="photos-delete" disabled={uploading} onClick={() => setConfirmDelete(true)}>Удалить фото</button>}
            </footer>}
        </Modal>}
    </main>;
}
