import { useState } from "react";
import { profileUrl, refresh, useResource, write } from "./api";
import { ActionDialog, Back, dateTime, invalid, Modal, ResourceStatus, useAddress } from "./ui";
import { getInitials } from "./current-user.js";
import "../../wwwroot/css/activities.css";
import "../../wwwroot/css/drives.css";

const timeFormat = new Intl.DateTimeFormat("ru-RU", { hour: "2-digit", minute: "2-digit" });
const seatPlural = new Intl.PluralRules("ru-RU");
const seatLabels = { one: "пассажирское место", few: "пассажирских места", many: "пассажирских мест" };
const maxSeats = 2_147_483_647;

function departureClock(value) {
    const date = new Date(value ?? NaN);
    return Number.isFinite(date.getTime()) ? timeFormat.format(date) : "Время не указано";
}

function initialsFor(name) {
    const parts = name.trim().split(/\s+/);
    return parts.length === 1 ? getInitials(name)
        : parts.slice(0, 2).map(part => Array.from(getInitials(part))[0]).join("");
}

function localDeparture(value) {
    const date = new Date(value ?? NaN);
    if (!Number.isFinite(date.getTime())) return "";
    return new Date(date.getTime() - date.getTimezoneOffset() * 60_000).toISOString().slice(0, 16);
}

function DriveForm({ drive, destination, save, close }) {
    const location = drive?.locationEnd ?? destination;
    const savedDeparture = localDeparture(drive?.departureTime);
    const minimumSeats = Math.max(1, drive?.passengersCount ?? 0);
    const [seats, setSeats] = useState(String(drive?.maxNumberSeats ?? minimumSeats));

    return <ActionDialog title={drive ? "Редактировать поездку" : "Новая поездка"} className="activities-dialog drives-dialog"
        submitText={drive ? "Сохранить" : "Создать"} close={close} fallback="Не удалось сохранить поездку." submit={values => {
        const address = values.get("address").trim();
        const departure = values.get("departure");
        const date = new Date(departure);
        const maxNumberSeats = Number(values.get("seats"));
        if (!address) throw invalid("Укажите точку сбора.");
        if (!Number.isFinite(date.getTime())) throw invalid("Укажите дату и время отправления.");
        if (!Number.isInteger(maxNumberSeats) || maxNumberSeats < minimumSeats || maxNumberSeats > maxSeats) {
            throw invalid("Укажите допустимое количество мест для пассажиров.");
        }

        return save({
            description: values.get("description").trim(),
            departureTime: drive && departure === savedDeparture ? drive.departureTime : date.toISOString(),
            maxNumberSeats,
            locationEnd: { address, coordinates: address === location?.address?.trim() ? location.coordinates ?? "" : "" }
        });
    }}>
        <label className="activity-field">Точка сбора
            <input name="address" required defaultValue={location?.address} placeholder="Найти локацию…" />
        </label>
        <label className="activity-field">Выезд
            <input name="departure" type="datetime-local" required defaultValue={savedDeparture} />
        </label>
        <div className="activity-field">
            <label htmlFor="drive-seats">Мест в машине</label>
            <div className="activity-stepper">
                <button type="button" aria-label="Уменьшить количество мест" disabled={Number(seats) <= minimumSeats}
                    onClick={() => setSeats(String(Math.max(minimumSeats, Number(seats) - 1)))}>−</button>
                <input id="drive-seats" name="seats" type="number" inputMode="numeric" min={minimumSeats} max={maxSeats}
                    step="1" required value={seats} onChange={event => setSeats(event.target.value)} />
                <button type="button" aria-label="Увеличить количество мест" disabled={Number(seats) >= maxSeats}
                    onClick={() => setSeats(String(Math.min(maxSeats, Math.max(minimumSeats, Number(seats) + 1))))}>+</button>
            </div>
        </div>
        <label className="activity-field">Описание (необязательно)
            <textarea name="description" rows={3} defaultValue={drive?.description} placeholder="Добавить детали…" />
        </label>
    </ActionDialog>;
}

function DriveCard({ drive, own, canJoin, open, choose }) {
    const address = useAddress(drive.locationEnd);
    const full = drive.availableSeats <= 0;
    const driverName = own ? "Вы" : drive.driverName;

    return <li className="activity-card">
        <button type="button" className="activity-card-open" onClick={open}>
            <span className="drive-card-heading">
                <strong>Могу подвезти</strong>
                {own && <span className="drive-badge">Вы водитель</span>}
            </span>
            <span className="drive-driver">
                <span className="drive-avatar" aria-hidden="true">{initialsFor(driverName)}</span>
                <strong>{driverName}</strong>
            </span>
            <span className="drive-location">
                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" aria-hidden="true">
                    <path d="M19 10c0 5-7 10-7 10s-7-5-7-10a7 7 0 1 1 14 0Z" /><circle cx="12" cy="10" r="2.5" />
                </svg>
                <span><strong>{address}</strong>
                    <time dateTime={drive.departureTime} title={dateTime(drive.departureTime)}>Выезд в {departureClock(drive.departureTime)}</time>
                </span>
            </span>
        </button>
        {!own && <>
            <div className="drive-card-seats">
                <span>{drive.maxNumberSeats} {seatLabels[seatPlural.select(drive.maxNumberSeats)]}</span>
                <span className="drive-badge" data-full={full}>{full ? "Мест нет" : `${drive.availableSeats} свободно`}</span>
            </div>
            {(drive.isPassenger || full || canJoin) && <button type="button" className="activity-card-membership"
                data-joined={drive.isPassenger} disabled={full && !drive.isPassenger} onClick={() => choose(drive.isPassenger ? "leave" : "join")}>
                {drive.isPassenger ? "Место занято · Отказаться" : full ? "Свободных мест нет" : "Занять место"}
            </button>}
        </>}
    </li>;
}

function DriveDetails({ drive, own, canJoin, close, choose }) {
    const address = useAddress(drive.locationEnd);
    return <Modal title="Могу подвезти" className="activities-dialog drives-dialog" onClose={close}>
        <header><h2>Могу подвезти</h2><button className="activities-close" type="button" onClick={close} aria-label="Закрыть">×</button></header>
        <div className="activity-details">
            <dl className="activity-detail-times">
                <div><dt>Выезд</dt><dd>{dateTime(drive.departureTime)}</dd></div>
                <div><dt>Точка сбора</dt><dd>{address}</dd></div>
                <div><dt>Заметки</dt><dd>{drive.description || "Заметок нет"}</dd></div>
            </dl>
            <section className="drive-passengers">
                <h3 id="drive-passengers-heading">Занято мест: {drive.passengersCount} из {drive.maxNumberSeats}</h3>
                {drive.passengers?.length > 0 && <ul aria-labelledby="drive-passengers-heading">
                    {drive.passengers.map(passenger => <li className="drive-driver" key={passenger.id}>
                        <span className="drive-avatar" aria-hidden="true">{initialsFor(passenger.name)}</span>
                        <strong>{passenger.name}</strong>
                    </li>)}
                </ul>}
            </section>
        </div>
        {own ? <footer className="activity-actions">
            <button type="button" className="activity-action" onClick={() => choose("form")}>Редактировать</button>
            <button type="button" className="activity-action activity-danger" onClick={() => choose("delete")}>Удалить</button>
        </footer> : (drive.isPassenger || canJoin) && <footer className="activity-actions">
            <button type="button" className="activity-action" onClick={() => choose(drive.isPassenger ? "leave" : "join")}>
                {drive.isPassenger ? "Отказаться от поездки" : "Занять место"}
            </button>
        </footer>}
    </Modal>;
}

const confirmations = {
    join: { title: "Занять место в поездке?", submitText: "Занять место", fallback: "Не удалось записаться в поездку." },
    leave: { title: "Отказаться от поездки?", submitText: "Отказаться", fallback: "Не удалось отменить запись.", danger: true },
    delete: { title: "Вы уверены, что хотите удалить эту поездку?", submitText: "Удалить", fallback: "Не удалось удалить поездку.", danger: true }
};

export default function Drives({ event, path, url }) {
    const carsUrl = `${url}/cars`;
    const resource = useResource(carsUrl);
    const viewer = useResource(event.isOrganizer ? null : profileUrl).data?.id ?? (event.isOrganizer ? event.organizerId : null);
    const [panel, setPanel] = useState(null);
    const close = () => setPanel(null);
    const drives = resource.data ?? [];
    const drive = drives.find(item => item.id === panel?.id);
    const isDriver = item => Boolean(viewer && item.driverId === viewer);
    const hasBooking = drives.some(item => item.isPassenger);
    const canJoin = Boolean(viewer && !hasBooking && !drives.some(isDriver));
    const confirmation = confirmations[panel?.type];

    async function change(suffix, method, data) {
        try {
            await write(`${carsUrl}${suffix}`, method, data);
        } catch (error) {
            if (error.status === 404 || error.status === 409) void refresh(carsUrl, true);
            throw error;
        }
        await refresh(carsUrl, true);
    }

    return <main className="activities-screen drives-screen">
        <header className="activities-header"><Back to={path} className="activities-back" /><h1>Поездки</h1></header>
        <ResourceStatus resource={resource} url={carsUrl} className="activities-status" retryClassName="activities-retry" loading="Загружаем поездки…" fallback="Не удалось загрузить поездки." />
        {resource.data && (drives.length ? <>
            <div className="activities-list"><section className="activity-day"><ul>
                {[...drives].sort((a, b) => Date.parse(a.departureTime) - Date.parse(b.departureTime)).map(item =>
                    <DriveCard key={item.id} drive={item} own={isDriver(item)} canJoin={canJoin}
                        open={() => setPanel({ type: "details", id: item.id })}
                        choose={type => setPanel({ type, id: item.id })} />)}
            </ul></section></div>
            {!hasBooking && <button type="button" className="activities-add activities-add-floating" aria-label="Добавить поездку" onClick={() => setPanel({ type: "form" })}>＋</button>}
        </> : <section className="activities-empty">
            <div className="activities-empty-circle" aria-hidden="true" />
            <h2>Поездок нет</h2>
            <p>Добавьте поездку первым.</p>
            <button type="button" className="activities-add activities-add-empty" onClick={() => setPanel({ type: "form" })}>Добавить</button>
        </section>)}
        {panel?.type === "details" && drive && <DriveDetails drive={drive} own={isDriver(drive)}
            canJoin={canJoin && drive.availableSeats > 0} close={close}
            choose={type => setPanel({ type, id: drive.id })} />}
        {panel?.type === "form" && (!panel.id || drive) && <DriveForm drive={drive} destination={event.eventLocation} close={close}
            save={data => change(drive ? `/${drive.id}` : "", drive ? "PATCH" : "POST", data)} />}
        {confirmation && drive && <ActionDialog {...confirmation} className="activities-dialog activity-membership-dialog drives-dialog" close={close}
            submit={() => panel.type === "delete" ? change(`/${drive.id}`, "DELETE") : change(`/${drive.id}/${panel.type}`, "POST")} />}
    </main>;
}
