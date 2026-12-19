import { newUuid } from "./uuid.js";

const groups = {
    participation: [
        ["repeatParticipation", "Повторное участие", 70, "≥ 70%", "Открыли приглашение и сделали разные действия за два или более запуска.", "открывших приглашение"],
        ["checklistAutonomy", "Автономность участников", 60, "60–70%", "Доля отметок «Возьму на себя», которые поставили участники.", "отметок"],
        ["earlyCollection", "Заблаговременность сборов", 80, "≥ 80%", "Доля начавшихся выездов, у которых сбор открыли за двое суток (48 часов) до начала или раньше.", "выездов с данными о сборе"],
        ["onTimePayment", "Дисциплина по бюджету", 80, "≥ 80%", "Участники отметили свой взнос полностью к началу выезда.", "участников со взносом"],
        ["reminders", "Напоминания о долге", 20, "< 20%", "Участники получили напоминание в Telegram за 24–48 часов.", "участников выездов со сбором"],
        ["seatOccupancy", "Заполняемость транспорта", 75, "≥ 75%", "Занятые пассажирские места от всех объявленных мест.", "пассажирских мест"],
    ],
    business: [
        ["averageExpenses", "Оборот на выезд", 25000, "25 000–30 000 ₽", "Средняя сумма записанных расходов на выезд, включая выезды без расходов.", "начавшихся выездов", "rubles"],
        ["rentalReady", "Выезды для партнёрства", 10, "≥ 10", "Выезды с датой, локацией и восемью или более участниками.", "выездов в периоде", "count"],
        ["beforeBooking", "Создание до бронирования", 50, "50–60%", "Доля выездов для партнёрства, созданных до бронирования (опрос пользователей).", "ответов организаторов"],
    ],
    surveys: [
        ["timeSaved", "Экономия времени", 50, "> 50%", "Среднее сокращение времени организатора по оценкам «до» и «после» (опрос пользователей).", "ответов организаторов"],
        ["workloadReduced", "Снятая нагрузка", 50, "50–60%", "Средняя доля рутинных вопросов, которые сервис взял на себя (опрос пользователей).", "ответов"],
    ],
};

const byId = id => document.getElementById(id);
const numbers = new Intl.NumberFormat("ru-RU", { maximumFractionDigits: 1 });
const monthFormat = new Intl.DateTimeFormat("ru-RU", { month: "short", year: "2-digit", timeZone: "UTC" });
const iso = date => date.toISOString().slice(0, 10);
const from = byId("from-date");
const to = byId("to-date");
const selector = byId("trend-metric");
const metrics = new Map();
let report;
let reportRequest;
let reportUrl;

from.value = iso(new Date(Date.now() - 89 * 86_400_000));
to.value = iso(new Date());

for (const [group, definitions] of Object.entries(groups)) {
    const grid = byId(group).querySelector(".analytics-grid");
    for (const [key, title, target, goal, description, denominator, unit] of definitions) {
        const card = byId("metric-card").content.firstElementChild.cloneNode(true);
        const button = card.querySelector("button");
        button.querySelector(".metric-name").textContent = title;
        button.addEventListener("click", () => {
            selector.value = key;
            renderTrend();
            byId("analytics-trend-title").scrollIntoView({ block: "center" });
        });
        const goalBadge = card.querySelector(".analytics-metric-value span");
        goalBadge.textContent = `Цель ${goal}`;
        card.querySelector("p").textContent = description;
        grid.append(card);
        selector.add(new Option(title, key));
        metrics.set(key, { title, target, goal, denominator, unit, card, button, goalBadge });
    }
}

function formatValue(value, unit) {
    if (value == null) return "—";
    return numbers.format(value) + (unit === "rubles" ? " ₽" : unit === "count" ? "" : "%");
}

function renderCards() {
    for (const [key, { unit, target, denominator, card, goalBadge }] of metrics) {
        const { value = null, sample = 0 } = report?.metrics[key] ?? {};
        const goalMet = key === "reminders" ? value < target : key === "timeSaved" ? value > target : value >= target;
        const scale = unit ? Math.max(target, value ?? 0) : 100;
        const progress = Math.max(0, Math.min(100, 100 * (value ?? 0) / scale));
        card.querySelector("strong").textContent = formatValue(value, unit);
        card.querySelector(".analytics-meter div").style.width = `${progress}%`;
        card.querySelector("small").textContent = sample ? `${numbers.format(sample)} · ${denominator}` : "Недостаточно данных";
        goalBadge.dataset.met = String(value != null && goalMet);
    }
}

function renderTrend() {
    const key = selector.value;
    const { title, target, goal, unit } = metrics.get(key);
    for (const [id, { card, button }] of metrics) {
        card.classList.toggle("analytics-metric-selected", key === id);
        button.setAttribute("aria-pressed", String(key === id));
    }
    const points = (report?.monthly ?? []).filter(({ metrics }) => metrics[key]?.sample > 0).slice(-12);
    const chart = byId("trend-chart");
    chart.hidden = points.length === 0;
    byId("trend-legend").hidden = chart.hidden;
    byId("trend-empty").hidden = !report || !chart.hidden;
    if (chart.hidden) return;

    chart.setAttribute("aria-label", title);
    const showGoal = unit !== "count";
    const values = points.map(({ metrics }) => metrics[key].value);
    const high = Math.max(unit === "count" ? 1 : unit === "rubles" ? target : 100, ...values);
    const low = Math.min(0, ...values);
    const position = value => (value - low) / (high - low) * 100;

    const labels = [high, (high + low) / 2, low].map(value => {
        const label = document.createElement("span");
        label.textContent = formatValue(value, unit);
        return label;
    });
    byId("trend-axis").replaceChildren(...labels);
    const columns = points.map(({ month }, index) => {
        const value = values[index];
        const column = byId("trend-column").content.firstElementChild.cloneNode(true);
        const monthLabel = monthFormat.format(new Date(month));
        const displayedValue = formatValue(value, unit);
        const bar = column.querySelector(".analytics-column-bar");
        bar.style.bottom = `${position(Math.min(0, value))}%`;
        bar.style.height = `${Math.abs(position(value) - position(0))}%`;
        column.querySelector(".analytics-column-value").textContent = displayedValue;
        column.querySelector(".analytics-month").textContent = monthLabel;
        column.setAttribute("aria-label", `${monthLabel}, ${displayedValue}`);
        return column;
    });
    const plot = byId("trend-plot");
    plot.replaceChildren(...columns);
    const legend = byId("trend-goal");
    legend.hidden = !showGoal;
    if (showGoal) {
        const line = document.createElement("div");
        line.className = "analytics-goal-line";
        line.style.bottom = `calc(2rem + (100% - 2rem) * ${position(target) / 100})`;
        plot.prepend(line);
        legend.textContent = `Цель ${goal}`;
    }
}

function reportStatus(message, retry = false) {
    byId("report-message").textContent = message;
    byId("report-notice").hidden = !message;
    byId("retry-report").hidden = !retry;
}

async function loadReport() {
    reportRequest?.abort();
    if (!from.validity.valid || !to.validity.valid || (from.value && to.value && from.value > to.value)) {
        report = undefined;
        reportUrl = undefined;
        renderCards();
        renderTrend();
        reportStatus("Проверьте даты начала и конца периода.");
        return;
    }

    const params = new URLSearchParams();
    if (from.value) params.set("from", from.value);
    if (to.value) params.set("to", to.value);
    const url = `/api/analytics?${params}`;
    if (url !== reportUrl) {
        report = undefined;
        renderCards();
    }
    renderTrend();
    const request = new AbortController();
    reportRequest = request;
    reportStatus("Загружаем показатели…");
    try {
        const response = await fetch(url, { credentials: "omit", cache: "no-store", signal: request.signal });
        if (!response.ok) throw new Error(`HTTP ${response.status}`);
        const data = await response.json();
        if (request.signal.aborted) return;
        report = data;
        reportUrl = url;
        renderCards();
        renderTrend();
        reportStatus("");
    } catch {
        if (!request.signal.aborted) reportStatus("Не удалось загрузить показатели.", true);
    }
}

selector.addEventListener("change", renderTrend);
from.addEventListener("change", loadReport);
to.addEventListener("change", loadReport);
byId("all-time").addEventListener("click", () => {
    from.value = "";
    to.value = "";
    void loadReport();
});
byId("retry-report").addEventListener("click", loadReport);
void loadReport();

const form = byId("survey-form");
const surveyMetric = form.elements.metric;
const surveyDate = form.elements.date;
const surveyStatus = byId("survey-status");
const fieldset = form.querySelector("fieldset");
const submit = form.querySelector("button[type=submit]");
let surveyId;
surveyDate.max = surveyDate.defaultValue = iso(new Date());

function showSurveyFields() {
    byId("survey-fields").replaceChildren(byId(`${surveyMetric.value}-fields`).content.cloneNode(true));
    surveyStatus.hidden = true;
}

surveyMetric.addEventListener("change", showSurveyFields);
showSurveyFields();
form.addEventListener("submit", async event => {
    event.preventDefault();
    if (fieldset.disabled) return;
    const fields = new FormData(form);
    const metric = fields.get("metric");
    fieldset.disabled = true;
    submit.textContent = "Сохраняем…";
    surveyStatus.hidden = true;
    try {
        surveyId ??= newUuid();
        const response = await fetch("/api/analytics/surveys", {
            method: "POST",
            credentials: "omit",
            headers: { "Content-Type": "application/json", "X-Analytics-Editor-Key": fields.get("key") },
            body: JSON.stringify({
                id: surveyId,
                metric,
                date: fields.get("date"),
                value: Number(fields.get("value")),
                beforeMinutes: metric === "timeSaved" ? Number(fields.get("beforeMinutes")) : null,
                eventId: metric === "beforeBooking" ? fields.get("eventId").trim() : null,
            }),
        });
        if (response.ok) {
            surveyId = undefined;
            form.reset();
            showSurveyFields();
            surveyStatus.textContent = "Ответ сохранён.";
            surveyStatus.setAttribute("role", "status");
            void loadReport();
        } else {
            surveyStatus.textContent = {
                400: "Проверьте значения и формат кода выезда.",
                403: "Ключ редактора не подошёл.",
                404: "Выезд с таким кодом не найден.",
                503: "Внесение ответов ещё не настроено.",
            }[response.status] ?? "Сохранить ответ не удалось. Попробуйте ещё раз.";
            surveyStatus.setAttribute("role", "alert");
        }
    } catch {
        surveyStatus.textContent = "Не удалось связаться с сервером. Попробуйте ещё раз.";
        surveyStatus.setAttribute("role", "alert");
    } finally {
        fieldset.disabled = false;
        submit.textContent = "Сохранить ответ";
        surveyStatus.hidden = false;
    }
});
