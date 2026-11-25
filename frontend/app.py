"""Veterinary clinic UI; all data is accessed through FastAPI."""
import os
import csv
import io
from html import escape
import streamlit.components.v1 as components
from datetime import datetime, time
from zoneinfo import ZoneInfo
import requests
import streamlit as st

API_URL = os.getenv("BACKEND_URL", os.getenv("API_URL", "http://127.0.0.1:8000")).rstrip("/")
st.set_page_config(page_title="Ветеринарлық клиника", page_icon="🐾", layout="wide")



def api(method, path, **kwargs):
    try:
        if st.session_state.get("access_token"):
            kwargs["headers"] = {"Authorization": f"Bearer {st.session_state['access_token']}"}
        response = requests.request(method, f"{API_URL}/api/{path}", timeout=10, **kwargs)
        if not response.ok:
            if response.status_code == 401:
                st.session_state.pop("access_token", None)
                st.session_state.pop("user", None)
                message = "Кіру деректерін тексеріңіз немесе сессияны жаңартып қайта кіріңіз."
            elif response.status_code == 403:
                message = "Бұл әрекетке әкімші рөлі қажет."
            elif response.status_code == 409:
                message = "Бұл логин тіркелген. Басқа логин таңдаңыз." if path == "auth/register" else "Бұл уақыт бос емес немесе жазба басқа мәліметтермен байланысты."
            elif response.status_code == 404:
                message = "Жазба табылмады. Тізімді жаңартыңыз."
            elif response.status_code == 422:
                message = "Логин мен құпиясөзді төменде көрсетілген талаптарға сай енгізіңіз." if path == "auth/register" else "Енгізілген мәліметтерді тексеріңіз: міндетті өрістер бос болмауы тиіс."
            else:
                message = "Сұранысты орындау мүмкін болмады. Кейінірек қайталаңыз."
            st.error(message)
            return None
        if response.status_code == 204:
            return {}
        return response.json()
    except requests.RequestException:
        st.error("Қызметке қосылу мүмкін болмады. Серверді іске қосып, бетті жаңартыңыз.")
        return None
    except ValueError:
        st.error("Серверден жарамсыз жауап келді. Кейінірек қайталаңыз.")
        return None


def submit(path, data):
    if any(isinstance(value, str) and not value.strip() for value in data.values()):
        st.warning("Барлық мәтіндік өрістерді толтырыңыз.")
    elif api("POST", path, json=data) is not None:
        st.session_state["notice"] = "Жазба сәтті қосылды."
        st.rerun()


def filtered(path, original, **params):
    params = {key: value for key, value in params.items() if value not in (None, "")}
    if not params:
        return original
    result = api("GET", path, params=params)
    return result if result is not None else []


def delete_panel(path, rows, labels):
    if not rows or st.session_state.get("user", {}).get("role") != "admin":
        return
    with st.expander("Жазбаны жою"):
        selected = st.selectbox("Жойылатын жазба", [row["id"] for row in rows],
                                format_func=lambda key: labels.get(key, str(key)), key=f"delete_select_{path}")
        st.caption("Жою қайтарылмайды. Байланысты жазбалары бар нысанды алдымен босату керек.")
        confirmed = st.checkbox("Осы жазбаны жоюды растаймын", key=f"confirm_{path}_{selected}")
        if st.button("Жою", key=f"delete_{path}", disabled=not confirmed):
            if api("DELETE", f"{path}/{selected}") is not None:
                st.session_state["notice"] = "Жазба жойылды."
                st.rerun()


if not st.session_state.get("access_token"):
    st.markdown("""<style>
.stApp {background:#f3f8f6;}
.stMainBlockContainer {max-width:560px;padding-top:4rem;}
h1,h2,h3 {color:#194b42;}
div[data-testid="stForm"] {background:white;border:1px solid #dce8e4;border-radius:20px;padding:24px;}
button[kind="primary"] {background:#197567;border-color:#197567;}
</style><div style="text-align:center;margin-bottom:24px"><div style="font-size:40px">🐾</div>
<h1 style="font-size:30px">Ветеринарлық клиника</h1>
<p style="color:#648078">Жануарларға қамқорлық — бір жерден</p></div>""", unsafe_allow_html=True)
    login_tab, register_tab = st.tabs(["Кіру", "Тіркелу"])
    with login_tab:
        st.subheader("Қош келдіңіз!")
        with st.form("login", clear_on_submit=True):
            username = st.text_input("Логин", key="login_username", max_chars=64)
            password = st.text_input("Құпиясөз", type="password", key="login_password", max_chars=256)
            if st.form_submit_button("Кіру", type="primary", width="stretch"):
                result = api("POST", "auth/login", json={"username": username, "password": password})
                if result is not None:
                    st.session_state["access_token"] = result["access_token"]
                    st.session_state["user"] = result["user"]
                    st.rerun()
    with register_tab:
        with st.form("register", clear_on_submit=True):
            st.subheader("Аккаунт ашу")
            st.caption("Жаңа аккаунт мәліметтерді қарауға мүмкіндік береді.")
            name = st.text_input("Логин", key="register_username", max_chars=64)
            st.caption("Логин: 3–64 латын әрпі, сан, нүкте, сызықша немесе астын сызу.")
            secret = st.text_input("Құпиясөз", type="password", key="register_password", max_chars=256)
            st.caption("Кемінде 12 таңба: үлкен/кіші латын әрпі, сан және арнайы таңба.")
            repeat = st.text_input("Құпиясөзді қайталаңыз", type="password", key="register_confirmation", max_chars=256)
            if st.form_submit_button("Тіркелу", type="primary", width="stretch"):
                if secret != repeat:
                    st.error("Құпиясөздер сәйкес келмейді.")
                elif api("POST", "auth/register", json={"username": name, "password": secret}) is not None:
                    st.success("Аккаунт ашылды! «Кіру» бөлімінен жүйеге кіріңіз.")
    st.stop()

st.markdown("""<style>
.stApp {background:#f5f8fa;color:#203b43;}
.stMainBlockContainer {padding-top:2rem;max-width:1320px;}
[data-testid="stSidebar"] {background:#e9f2ef;}
h1,h2,h3 {color:#163f3a;}
[data-testid="stMetric"], [data-testid="stForm"] {background:white;border:1px solid #e1e9e7;border-radius:14px;padding:18px;}
button[kind="primary"] {background:#187867;border-color:#187867;}
</style>""", unsafe_allow_html=True)
can_edit = st.session_state.get("user", {}).get("role") == "admin"
with st.sidebar:
    st.header("🐾 VetCare")
    st.caption("Ветеринарлық клиника")
    section = st.radio("Бөлімдер", ["Басты бет", "Қабылдаулар", "Жануарлар", "Иелері", "Ветеринарлар", "Анықтама"], key="navigation")
    st.divider()
    st.write(st.session_state.get("user", {}).get("username", ""))
    st.caption("Әкімші · толық қолжетімділік" if can_edit else "Қарау режимі")
    st.button("Тізімді жаңарту", key="refresh", width="stretch")
    if st.button("Шығу", key="logout", width="stretch"):
        if api("POST", "auth/logout") is not None:
            st.session_state.clear()
            st.rerun()
st.title(section)
if not can_edit:
    st.info("Сіз қарау режиміндесіз. Жазба қосу немесе өзгерту үшін клиника әкімшісіне хабарласыңыз.")


def go(section):
    st.session_state["navigation"] = section


def table_tools(title, rows, key):
    st.caption(f"Табылды: {len(rows)} жазба")
    if not rows:
        st.info("Сәйкес жазба жоқ. Іздеу сөзін немесе сүзгіні өзгертіңіз.")
        return
    st.dataframe(rows, width="stretch", hide_index=True)
    columns = list(rows[0])
    output = io.StringIO()
    writer = csv.DictWriter(output, fieldnames=columns)
    writer.writeheader(); writer.writerows(rows)
    st.download_button("Кестені жүктеу (CSV)", output.getvalue().encode("utf-8-sig"),
                       file_name=f"{key}.csv", mime="text/csv", key=f"csv_{key}")
    with st.expander("Басып шығару / PDF сақтау"):
        st.caption("Төмендегі батырманы басыңыз. Ашылған терезеде принтерді немесе «PDF ретінде сақтау» таңдаңыз.")
        heading = ''.join(f'<th>{escape(str(c))}</th>' for c in columns)
        body = ''.join('<tr>'+''.join(f'<td>{escape(str(row[c]))}</td>' for c in columns)+'</tr>' for row in rows)
        components.html(f'''<html lang="kk"><head><meta charset="utf-8"><style>
body{{font:14px Arial;color:#183c36}}table{{border-collapse:collapse;width:100%}}td,th{{border:1px solid #ccc;padding:8px;text-align:left}}button{{padding:12px;background:#187867;color:white;border:0;border-radius:8px;cursor:pointer}}@media print{{button{{display:none}}}}
</style></head><body><button onclick="window.print()">Басып шығару</button><h2>{escape(title)}</h2><table><thead><tr>{heading}</tr></thead><tbody>{body}</tbody></table></body></html>''', height=340, scrolling=True)


def order_rows(rows, key):
    choice = st.selectbox("Сұрыптау", ["Алдымен жаңалары", "Алдымен бұрынғылары", "Аты бойынша А–Я", "Аты бойынша Я–А"], key=f"sort_{key}")
    return sorted(rows, key=(lambda r: r['name'].casefold()) if 'бойынша' in choice else (lambda r: r['id']),
                  reverse=choice in ("Алдымен жаңалары", "Аты бойынша Я–А"))


def edit_panel(path, rows, labels):
    if not can_edit or not rows:
        return
    with st.expander("Мәліметті өзгерту"):
        record_id = st.selectbox("Өзгертілетін жазба", [r['id'] for r in rows], format_func=labels.get, key=f"edit_{path}")
        record = next(r for r in rows if r['id'] == record_id)
        with st.form(f"edit_form_{path}_{record_id}"):
            changes = {}
            for field, value in record.items():
                if field == 'id':
                    continue
                label = {"name":"Аты-жөні / атауы", "phone":"Телефон", "species":"Жануар түрі", "age_years":"Жасы", "specialty":"Мамандануы", "reason":"Келу себебі"}.get(field, field)
                mappings = {"owner_id": ("Иесі", owner_names), "pet_id": ("Жануар", pet_names), "veterinarian_id": ("Ветеринар", vet_names)}
                if field in mappings:
                    title, names = mappings[field]
                    ids = list(names)
                    changes[field] = st.selectbox(title, ids, index=ids.index(value), format_func=names.get)
                elif field == 'starts_at':
                    dt = datetime.fromisoformat(value)
                    day = st.date_input("Күні", value=dt.date())
                    clock = st.time_input("Уақыты", value=dt.time())
                    changes[field] = datetime.combine(day, clock).isoformat()
                elif isinstance(value, int):
                    changes[field] = st.number_input(label, min_value=0, max_value=100, value=value, step=1)
                else:
                    changes[field] = st.text_input(label, value=value)
            if st.form_submit_button("Өзгерістерді сақтау", type="primary"):
                if any(isinstance(v, str) and not v.strip() for v in changes.values()):
                    st.warning("Міндетті өрістерді толтырыңыз.")
                elif api("PATCH", f"{path}/{record_id}", json=changes) is not None:
                    st.session_state["notice"] = "Өзгерістер сақталды."
                    st.rerun()


if "notice" in st.session_state:
    st.success(st.session_state.pop("notice"))

collections = {}
for path in ("owners", "pets", "veterinarians", "appointments"):
    collections[path] = api("GET", path)
    if collections[path] is None:
        st.stop()
owners, pets, vets, appointments = (collections[path] for path in ("owners", "pets", "veterinarians", "appointments"))


owner_names = {o["id"]: f'{o["name"]} (№{o["id"]})' for o in owners}
pet_names = {p["id"]: f'{p["name"]} — {p["species"]} (№{p["id"]})' for p in pets}
vet_names = {v["id"]: f'{v["name"]} — {v["specialty"]} (№{v["id"]})' for v in vets}
if section == "Басты бет":
    st.caption("Клиниканың күнделікті жұмысы: клиенттер, жануарлар және қабылдаулар.")
    for column, label, items in zip(st.columns(4), ["Иелері", "Жануарлар", "Ветеринарлар", "Қабылдаулар"], [owners, pets, vets, appointments]):
        column.metric(label, len(items))
    st.subheader("Жылдам әрекеттер")
    for col, label, target in zip(st.columns(3), ["Қабылдауларды ашу", "Жануарды тіркеу", "Иесін тіркеу"], ["Қабылдаулар", "Жануарлар", "Иелері"]):
        col.button(label, on_click=go, args=(target,), width="stretch", type="primary")
    st.info("Жаңа клиент келді ме? Алдымен иесін, кейін жануарын тіркеңіз. Содан кейін қабылдауға жазыңыз.")
    today = datetime.now(ZoneInfo("Asia/Qyzylorda")).date()
    st.subheader("Бүгінгі қабылдаулар")
    today_rows = sorted([a for a in appointments if datetime.fromisoformat(a['starts_at']).date() == today], key=lambda a: a['starts_at'])
    table_tools("Бүгінгі қабылдаулар", [{"Уақыты": a['starts_at'][11:16], "Жануар": pet_names.get(a['pet_id'], "—"), "Ветеринар": vet_names.get(a['veterinarian_id'], "—"), "Келу себебі": a['reason']} for a in today_rows], "today")

if section == "Анықтама":
    st.subheader("Жұмысты неден бастаймын?")
    st.markdown("1. **Иелері** → **Жаңа иесін қосу**: аты-жөні мен телефонын енгізіңіз.\n2. **Жануарлар** → **Жаңа жануар қосу**: жануарды тіркеп, иесін таңдаңыз.\n3. **Қабылдаулар** → **Жаңа қабылдау**: жануар, ветеринар, күн және уақытты таңдаңыз.")
    st.subheader("Керекті жазбаны қалай табамын?")
    st.write("Іздеу өрісіне атын жазыңыз. Сүзгі тек қажетті жазбаларды қалдырады; сұрыптау олардың ретін өзгертеді. Барлығын көру үшін іздеуді тазалап, сүзгіден «Барлығы» таңдаңыз.")
    st.subheader("Өзгерту, жою және басып шығару")
    st.write("«Мәліметті өзгерту» бөлімінде жазбаны таңдап, түзетіңіз. «Жазбаны жою» бөлімінде жоюды растаңыз. Кесте астындағы «Басып шығару / PDF сақтау» арқылы дәл көрсетілген тізімді басып шығарыңыз.")
    st.info("Қабылдау талоны — жазылу туралы мәлімет. Ол медициналық қорытынды немесе денсаулық туралы анықтама емес.")

if section == "Иелері":
    owner_search = st.text_input("Иесінің аты бойынша іздеу", key="owner_search")
    shown_owners = order_rows(filtered("owners", owners, search=owner_search.strip()), "owners")
    with st.expander("Жаңа иесін қосу"), st.form("owner"):
        name = st.text_input("Иесінің аты-жөні", max_chars=100)
        phone = st.text_input("Телефон нөмірі", max_chars=30)
        if st.form_submit_button("Иесін қосу", disabled=not can_edit):
            submit("owners", dict(name=name.strip(), phone=phone.strip()))
    table_tools("Жануар иелері", [{"ID": o["id"], "Аты-жөні": o["name"], "Телефон": o["phone"]} for o in shown_owners], "owners")
    edit_panel("owners", shown_owners, owner_names)
    delete_panel("owners", shown_owners, owner_names)

if section == "Жануарлар":
    pet_search = st.text_input("Жануар аты бойынша іздеу", key="pet_search")
    species_filter = st.selectbox("Түрі бойынша сүзу", ["Барлығы", "Мысық", "Ит", "Құс", "Қоян", "Басқа"], key="species_filter")
    ages = st.slider("Жас аралығы", 0, 100, (0, 100), key="age_filter")
    shown_pets = filtered("pets", pets, search=pet_search.strip(),
                          species=None if species_filter == "Барлығы" else species_filter,
                          min_age=ages[0], max_age=ages[1])
    if owners:
        with st.expander("Жаңа жануар қосу"), st.form("pet"):
            name = st.text_input("Жануардың аты", max_chars=100)
            species = st.selectbox("Жануардың түрі", ["Мысық", "Ит", "Құс", "Қоян", "Басқа"])
            age = st.number_input("Толық жасы (жыл)", min_value=0, max_value=100, step=1)
            owner_id = st.selectbox("Иесі", list(owner_names), format_func=owner_names.get)
            if st.form_submit_button("Жануар қосу", disabled=not can_edit):
                submit("pets", dict(name=name.strip(), species=species, age_years=age, owner_id=owner_id))
    else:
        st.info("Алдымен «Иелері» бөлімінде жануардың иесін тіркеңіз.")
    shown_pets = order_rows(shown_pets, "pets")
    table_tools("Жануарлар", [{"ID": p["id"], "Аты": p["name"], "Түрі": p["species"], "Жасы": p["age_years"], "Иесі": owner_names.get(p["owner_id"], "Иесі табылмады")} for p in shown_pets], "pets")
    edit_panel("pets", shown_pets, pet_names)
    delete_panel("pets", shown_pets, pet_names)

if section == "Ветеринарлар":
    vet_search = st.text_input("Ветеринар аты бойынша іздеу", key="vet_search")
    shown_vets = filtered("veterinarians", vets, search=vet_search.strip())
    with st.expander("Жаңа ветеринар қосу"), st.form("vet"):
        name = st.text_input("Ветеринардың аты-жөні", max_chars=100)
        specialty = st.text_input("Мамандануы", max_chars=100, placeholder="Мысалы: жалпы практика")
        if st.form_submit_button("Ветеринар қосу", disabled=not can_edit):
            submit("veterinarians", dict(name=name.strip(), specialty=specialty.strip()))
    shown_vets = order_rows(shown_vets, "vets")
    table_tools("Ветеринарлар", [{"ID": v["id"], "Аты-жөні": v["name"], "Мамандануы": v["specialty"]} for v in shown_vets], "vets")
    edit_panel("veterinarians", shown_vets, vet_names)
    delete_panel("veterinarians", shown_vets, vet_names)

if section == "Қабылдаулар":
    reason_search = st.text_input("Келу себебі бойынша іздеу", key="reason_search")
    shown_visits = filtered("appointments", appointments, search=reason_search.strip())
    st.caption("Клиниканың жергілікті уақыты: Asia/Qyzylorda (UTC+5).")
    if pets and vets:
        with st.expander("Жаңа қабылдау"), st.form("appointment"):
            pet_id = st.selectbox("Жануар", list(pet_names), format_func=pet_names.get)
            veterinarian_id = st.selectbox("Ветеринар", list(vet_names), format_func=vet_names.get)
            day = st.date_input("Қабылдау күні", value=datetime.now(ZoneInfo("Asia/Qyzylorda")).date())
            clock = st.time_input("Қабылдау уақыты", value=time(10, 0), step=1800)
            reason = st.text_area("Келу себебі", max_chars=500, placeholder="Мысалы: жоспарлы тексеру")
            if st.form_submit_button("Қабылдауға жазу", disabled=not can_edit):
                submit("appointments", dict(pet_id=pet_id, veterinarian_id=veterinarian_id,
                       starts_at=datetime.combine(day, clock).isoformat(), reason=reason.strip()))
    else:
        st.info("Қабылдауға жазу үшін алдымен иесін, жануарды және ветеринарды тіркеңіз.")
    with st.expander("Сүзгілер", expanded=True):
        c1, c2, c3 = st.columns(3)
        period = c1.selectbox("Кезең", ["Барлығы", "Бүгін", "Алдағы қабылдаулар"], key="visit_period")
        vet_filter = c2.selectbox("Ветеринар бойынша", [None]+list(vet_names), format_func=lambda v: "Барлығы" if v is None else vet_names[v])
        visit_order = c3.selectbox("Сұрыптау", ["Жақын күннен бастап", "Соңғы күннен бастап"])
    now = datetime.now(ZoneInfo("Asia/Qyzylorda")).replace(tzinfo=None)
    shown_visits = [a for a in shown_visits if (vet_filter is None or a['veterinarian_id'] == vet_filter)
        and (period != "Бүгін" or datetime.fromisoformat(a['starts_at']).date() == now.date())
        and (period != "Алдағы қабылдаулар" or datetime.fromisoformat(a['starts_at']) >= now)]
    shown_visits = sorted(shown_visits, key=lambda a: a['starts_at'], reverse=visit_order == "Соңғы күннен бастап")
    if shown_visits:
        table_tools("Қабылдаулар тізімі", [{"ID": a["id"], "Күні мен уақыты": datetime.fromisoformat(a["starts_at"]).strftime("%d.%m.%Y %H:%M"),
                       "Жануар": pet_names.get(a["pet_id"], "Жануар табылмады"), "Ветеринар": vet_names.get(a["veterinarian_id"], "Ветеринар табылмады"),
                       "Келу себебі": a["reason"]} for a in shown_visits], "appointments")
        edit_panel("appointments", shown_visits, {a["id"]: f"№{a['id']} · {a['starts_at']}" for a in shown_visits})
        delete_panel("appointments", shown_visits, {a["id"]: f"№{a['id']} · {pet_names.get(a['pet_id'], 'Жануар')} · {a['starts_at']}" for a in shown_visits})
    else:
        st.info("Бұл іздеу бойынша қабылдаулар жоқ.")

    if shown_visits:
        with st.expander("Қабылдау талонын шығару"):
            ticket_id = st.selectbox("Қабылдауды таңдаңыз", [a['id'] for a in shown_visits], format_func=lambda i: next(f"{a['starts_at'][:16].replace('T', ' ')} · {pet_names.get(a['pet_id'], '—')}" for a in shown_visits if a['id'] == i))
            a = next(a for a in shown_visits if a['id'] == ticket_id)
            table_tools("Қабылдау талоны", [{"Талон №": a['id'], "Күні мен уақыты": a['starts_at'][:16].replace('T', ' '), "Жануар": pet_names.get(a['pet_id'], '—'), "Ветеринар": vet_names.get(a['veterinarian_id'], '—'), "Келу себебі": a['reason']}], "ticket")
