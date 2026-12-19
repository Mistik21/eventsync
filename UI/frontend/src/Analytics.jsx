import { useState } from "react";
import { refresh, useResource } from "./api";
import { Link } from "./navigation";
import { newUuid } from "./session";
import "../../wwwroot/css/analytics.css";

const groups = [
    { title: "Участие и подготовка", id: "participation", metrics: [
        ["repeatParticipation", "Повторное участие", 70, "≥ 70%", "Открыли приглашение и сделали разные действия за два или более запуска.", "открывших приглашение"],
        ["checklistAutonomy", "Автономность участников", 60, "60–70%", "Доля отметок «Возьму на себя», которые поставили участники.", "отметок"],
        ["earlyCollection", "Заблаговременность сборов", 80, "≥ 80%", "Все взносы отмечены минимум за двое суток до начала.", "выездов со сбором"],
        ["onTimePayment", "Дисциплина по бюджету", 80, "≥ 80%", "Участники отметили свой взнос полностью к началу выезда.", "участников со взносом"],
        ["reminders", "Напоминания о долге", 20, "< 20%", "Участники получили напоминание в Telegram за 24–48 часов.", "участников выездов со сбором"],
        ["seatOccupancy", "Заполняемость транспорта", 75, "≥ 75%", "Занятые пассажирские места от всех объявленных мест.", "пассажирских мест"],
    ] },
    { title: "Потенциал монетизации", id: "business", metrics: [
        ["averageExpenses", "Оборот на выезд", 25000, "25 000–30 000 ₽", "Средняя сумма записанных расходов на выезд, включая выезды без расходов.", "начавшихся выездов", "rubles"],
        ["rentalReady", "Выезды для партнёрства", 10, "≥ 10", "Выезды с датой, локацией и восемью или более участниками.", "выездов в периоде", "count"],
        ["beforeBooking", "Создание до бронирования", 50, "50–60%", "Доля выездов для партнёрства, созданных до брони по ответам организаторов.", "ответов организаторов"],
    ] },
    { title: "Опросы", id: "surveys", metrics: [
        ["timeSaved", "Экономия времени", 50, "> 50%", "Среднее сокращение времени организатора по оценкам «до» и «после».", "ответов организаторов"],
        ["workloadReduced", "Снятая нагрузка", 50, "50–60%", "Средняя доля рутинных вопросов, которую сервис взял на себя по оценкам респондентов.", "ответов"],
    ] },
];
const metrics = groups.flatMap(group => group.metrics);
const numbers = new Intl.NumberFormat("ru-RU", { maximumFractionDigits: 1 });
const monthFormat = new Intl.DateTimeFormat("ru-RU", { month: "short", year: "2-digit", timeZone: "UTC" });
const iso = date => date.toISOString().slice(0, 10);
const today = () => iso(new Date());
const dateBefore = days => iso(new Date(Date.now() - days * 86_400_000));

function formatValue(value, unit) {
    if (value == null) return "—";
    return numbers.format(value) + (unit === "rubles" ? " ₽" : unit === "count" ? "" : "%");
}

function Trend({ selected, setSelected, monthly }) {
    const metric = metrics.find(item => item[0] === selected);
    const [key, title, target, goal, , , unit] = metric;
    const showGoal = unit !== "count";
    const points = monthly.filter(point => point.metrics[key]?.sample > 0).slice(-12);
    const values = points.map(point => point.metrics[key].value);
    const max = Math.max(showGoal ? unit === "rubles" ? target : 100 : 1, ...values);
    const min = Math.min(0, ...values);
    const position = value => (value - min) / (max - min) * 100;
    return <section className="analytics-trend" aria-labelledby="analytics-trend-title">
        <div className="analytics-trend-header">
            <div><h2 id="analytics-trend-title">Динамика по месяцам</h2><p>До 12 месяцев, в которых есть данные</p></div>
            <label><span className="analytics-sr-only">Показатель на диаграмме</span>
                <select value={selected} onChange={event => setSelected(event.target.value)}>
                    {metrics.map(([id, name]) => <option key={id} value={id}>{name}</option>)}
                </select>
            </label>
        </div>
        {points.length ? <>
            <div className="analytics-chart" aria-label={title}>
                <div className="analytics-axis" aria-hidden="true">
                    <span>{formatValue(max, unit)}</span><span>{formatValue((max + min) / 2, unit)}</span><span>{formatValue(min, unit)}</span>
                </div>
                <div className="analytics-plot">
                    {showGoal && <div className="analytics-goal-line" style={{ bottom: `calc(2rem + (100% - 2rem) * ${position(target) / 100})` }} />}
                    {points.map(({ month, metrics: values }) => {
                        const value = values[key].value;
                        const formattedMonth = monthFormat.format(new Date(month));
                        return <div key={month} className="analytics-column" tabIndex={0} aria-label={`${formattedMonth}, ${formatValue(value, unit)}`}>
                            <div className="analytics-column-track">
                                <span className="analytics-column-bar" style={{
                                    bottom: `${position(Math.min(0, value))}%`,
                                    height: `${Math.abs(position(value) - position(0))}%`,
                                }} />
                                <span className="analytics-column-value">{formatValue(value, unit)}</span>
                            </div>
                            <span className="analytics-month">{formattedMonth}</span>
                        </div>;
                    })}
                </div>
            </div>
            <div className="analytics-legend"><span>Фактическое значение</span>{showGoal && <span>Цель {goal}</span>}</div>
        </> : <div className="analytics-empty"><span aria-hidden="true">▥</span><strong>Пока нет данных за этот период</strong><p>Выберите другой показатель или измените даты.</p></div>}
    </section>;
}

function MetricCard({ metric, data, selected, onSelect }) {
    const [key, title, target, goal, description, denominator, unit] = metric;
    const { value = null, sample = 0 } = data ?? {};
    const met = value != null && (key === "reminders" ? value < target : key === "timeSaved" ? value > target : value >= target);
    const progress = Math.max(0, Math.min(100, 100 * (value ?? 0) / (unit ? Math.max(target, value ?? 0) : 100)));
    return <article className={`analytics-metric${selected ? " analytics-metric-selected" : ""}`}>
        <button type="button" className="analytics-metric-title" aria-pressed={selected} onClick={onSelect}>{title}<span aria-hidden="true">↗</span></button>
        <div className="analytics-metric-value"><strong>{formatValue(value, unit)}</strong><span data-met={met}>Цель {goal}</span></div>
        <div className="analytics-meter" aria-hidden="true"><div style={{ width: `${progress}%` }} /></div>
        <p>{description}</p>
        <small>{sample ? `${numbers.format(sample)} · ${denominator}` : "Недостаточно данных"}</small>
    </article>;
}

function SurveyForm({ onSaved }) {
    const [metric, setMetric] = useState("timeSaved");
    const [requestId, setRequestId] = useState(newUuid);
    const [status, setStatus] = useState(null);
    const [pending, setPending] = useState(false);

    async function submit(event) {
        event.preventDefault();
        const form = event.currentTarget;
        const fields = new FormData(form);
        const key = fields.get("key");
        setPending(true);
        setStatus(null);
        try {
            const response = await fetch("/api/analytics/surveys", {
                method: "POST",
                headers: { "Content-Type": "application/json", "X-Analytics-Editor-Key": key },
                body: JSON.stringify({
                    id: requestId,
                    metric,
                    date: fields.get("date"),
                    value: Number(fields.get("value")),
                    beforeMinutes: metric === "timeSaved" ? Number(fields.get("beforeMinutes")) : null,
                    eventId: metric === "beforeBooking" ? fields.get("eventId").trim() : null,
                }),
            });
            if (!response.ok) {
                setStatus({ error: {
                    400: "Проверьте значения и формат кода выезда.",
                    403: "Ключ редактора не подошёл.",
                    404: "Выезд с таким кодом не найден.",
                    503: "Внесение ответов ещё не настроено.",
                }[response.status] ?? "Сохранить ответ не удалось. Попробуйте ещё раз." });
                return;
            }
            form.reset();
            setMetric("timeSaved");
            setRequestId(newUuid());
            setStatus({ success: "Ответ сохранён." });
            onSaved();
        } catch {
            setStatus({ error: "Не удалось связаться с сервером. Попробуйте ещё раз." });
        } finally {
            setPending(false);
        }
    }

    return <details className="analytics-survey">
        <summary>Добавить ответ опроса</summary>
        <form onSubmit={submit}>
            <fieldset disabled={pending}>
                <div className="analytics-form-grid">
                    <label>Показатель<select value={metric} onChange={event => { setMetric(event.target.value); setStatus(null); }}>
                        <option value="timeSaved">Экономия времени</option>
                        <option value="workloadReduced">Снятая нагрузка</option>
                        <option value="beforeBooking">Создание до бронирования</option>
                    </select></label>
                    <label>Дата ответа<input name="date" type="date" required min="2000-01-01" max={today()} defaultValue={today()} /></label>
                    {metric === "timeSaved" && <>
                        <label>До EventSync, минут<input name="beforeMinutes" type="number" min="1" max="525600" required /></label>
                        <label>С EventSync, минут<input key="after" name="value" type="number" min="0" max="525600" required /></label>
                    </>}
                    {metric === "workloadReduced" && <label>Доля снятой нагрузки, %<input key="workload" name="value" type="number" min="0" max="100" required /></label>}
                    {metric === "beforeBooking" && <>
                        <label>Код выезда<input name="eventId" type="text" required autoComplete="off" /></label>
                        <label>Когда создали выезд?<select name="value" defaultValue="" required>
                            <option value="" disabled>Выберите ответ</option><option value="1">До бронирования</option><option value="0">После бронирования</option>
                        </select></label>
                    </>}
                    <label>Ключ редактора<input name="key" type="password" autoComplete="off" required /></label>
                </div>
                <button className="analytics-primary" type="submit">{pending ? "Сохраняем…" : "Сохранить ответ"}</button>
            </fieldset>
            {status && <p role={status.error ? "alert" : "status"}>{status.error ?? status.success}</p>}
        </form>
    </details>;
}

export default function Analytics() {
    const [period, setPeriod] = useState({ from: dateBefore(89), to: today() });
    const [selected, setSelected] = useState("repeatParticipation");
    const invalidPeriod = period.from && period.to && period.from > period.to;
    const filters = new URLSearchParams(Object.entries(period).filter(([, value]) => value));
    const url = `/api/analytics?${filters}`;
    const report = useResource(url, !invalidPeriod);
    const data = invalidPeriod ? null : report.data;

    function selectMetric(key) {
        setSelected(key);
        document.getElementById("analytics-trend-title")?.scrollIntoView({ block: "center" });
    }

    return <div className="analytics-shell">
        <aside className="analytics-sidebar">
            <Link className="analytics-brand" to="/"><span aria-hidden="true">▥</span>EventSync</Link>
            <nav aria-label="Разделы аналитики">
                <a href="#overview">Обзор</a>
                {groups.map(group => <a href={`#${group.id}`} key={group.id}>{group.title}</a>)}
            </nav>
            <Link className="analytics-back" to="/">← К событиям</Link>
        </aside>
        <main className="analytics-main" id="overview">
            <header className="analytics-heading">
                <div><h1>Аналитика EventSync</h1><p>Участие, бюджет и организация выездов</p></div>
                <div className="analytics-filters" aria-label="Период отчёта">
                    <label>С <input aria-label="Начало периода" type="date" min="2000-01-01" max="2100-12-31" value={period.from} onChange={event => setPeriod({ ...period, from: event.target.value })} /></label>
                    <label>По <input aria-label="Конец периода" type="date" min="2000-01-01" max="2100-12-31" value={period.to} onChange={event => setPeriod({ ...period, to: event.target.value })} /></label>
                    <button type="button" onClick={() => setPeriod({ from: "", to: "" })}>Всё время</button>
                </div>
            </header>
            {invalidPeriod ? <p className="analytics-notice" role="alert">Дата начала должна быть раньше даты конца или совпадать с ней.</p>
                : report.error ? <p className="analytics-notice" role="alert">Не удалось загрузить показатели. <button onClick={() => refresh(url, true)}>Повторить</button></p>
                : !data && <p className="analytics-notice" role="status">Загружаем показатели…</p>}
            {data && <>
                <Trend monthly={data.monthly} selected={selected} setSelected={setSelected} />
                {groups.map(group => <section key={group.id} id={group.id} className="analytics-group" aria-labelledby={`${group.id}-title`}>
                    <h2 id={`${group.id}-title`}>{group.title}</h2>
                    <div className="analytics-grid">
                        {group.metrics.map(metric => <MetricCard key={metric[0]} metric={metric} data={data.metrics[metric[0]]} selected={selected === metric[0]} onSelect={() => selectMetric(metric[0])} />)}
                    </div>
                </section>)}
                <p className="analytics-method">Период считается по дате начала выезда или дате ответа опроса. История действий и сроков собирается с момента запуска аналитики.</p>
            </>}
            <SurveyForm onSaved={() => { if (!invalidPeriod) void refresh(url, true); }} />
        </main>
    </div>;
}
