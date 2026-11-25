"""Veterinary clinic UI; all data is accessed through FastAPI."""
import os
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

st.title("🐾 Ветеринарлық клиника")
st.caption("Қабылдауларды есепке алу")

can_edit = st.session_state.get("user", {}).get("role") == "admin"
with st.sidebar:
    st.header("Клиника")
    st.write("Жануарларды тіркеу және қабылдауларды басқару")
    st.caption("Жұмыс реті: иесі → жануар → ветеринар → қабылдау.")
    st.button("Тізімді жаңарту", key="refresh")
    st.write(st.session_state.get("user", {}).get("username", ""))
    st.caption("Әкімші" if can_edit else "Тек оқу құқығы")
    if st.button("Шығу", key="logout"):
        if api("POST", "auth/logout") is not None:
            st.session_state.clear()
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
for column, label, items in zip(st.columns(4), ["Иелері", "Жануарлар", "Ветеринарлар", "Қабылдаулар"], [owners, pets, vets, appointments]):
    column.metric(label, len(items))

tab_visits, tab_pets, tab_owners, tab_vets = st.tabs(["Қабылдаулар", "Жануарлар", "Иелері", "Ветеринарлар"])
with tab_owners:
    owner_search = st.text_input("Иесінің аты бойынша іздеу", key="owner_search")
    shown_owners = filtered("owners", owners, search=owner_search.strip())
    st.subheader("Жануар иесін тіркеу")
    with st.form("owner"):
        name = st.text_input("Иесінің аты-жөні", max_chars=100)
        phone = st.text_input("Телефон нөмірі", max_chars=30)
        if st.form_submit_button("Иесін қосу", disabled=not can_edit):
            submit("owners", dict(name=name.strip(), phone=phone.strip()))
    st.dataframe([{"ID": o["id"], "Аты-жөні": o["name"], "Телефон": o["phone"]} for o in shown_owners], width="stretch")
    delete_panel("owners", shown_owners, owner_names)

with tab_pets:
    pet_search = st.text_input("Жануар аты бойынша іздеу", key="pet_search")
    species_filter = st.selectbox("Түрі бойынша сүзу", ["Барлығы", "Мысық", "Ит", "Құс", "Қоян", "Басқа"], key="species_filter")
    ages = st.slider("Жас аралығы", 0, 100, (0, 100), key="age_filter")
    shown_pets = filtered("pets", pets, search=pet_search.strip(),
                          species=None if species_filter == "Барлығы" else species_filter,
                          min_age=ages[0], max_age=ages[1])
    st.subheader("Жануарды тіркеу")
    if owners:
        with st.form("pet"):
            name = st.text_input("Жануардың аты", max_chars=100)
            species = st.selectbox("Жануардың түрі", ["Мысық", "Ит", "Құс", "Қоян", "Басқа"])
            age = st.number_input("Толық жасы (жыл)", min_value=0, max_value=100, step=1)
            owner_id = st.selectbox("Иесі", list(owner_names), format_func=owner_names.get)
            if st.form_submit_button("Жануар қосу", disabled=not can_edit):
                submit("pets", dict(name=name.strip(), species=species, age_years=age, owner_id=owner_id))
    else:
        st.info("Алдымен «Иелері» бөлімінде жануардың иесін тіркеңіз.")
    st.dataframe([{"ID": p["id"], "Аты": p["name"], "Түрі": p["species"], "Жасы": p["age_years"], "Иесі": owner_names.get(p["owner_id"], "Иесі табылмады")} for p in shown_pets], width="stretch")
    delete_panel("pets", shown_pets, pet_names)

with tab_vets:
    vet_search = st.text_input("Ветеринар аты бойынша іздеу", key="vet_search")
    shown_vets = filtered("veterinarians", vets, search=vet_search.strip())
    st.subheader("Ветеринарды тіркеу")
    with st.form("vet"):
        name = st.text_input("Ветеринардың аты-жөні", max_chars=100)
        specialty = st.text_input("Мамандануы", max_chars=100, placeholder="Мысалы: жалпы практика")
        if st.form_submit_button("Ветеринар қосу", disabled=not can_edit):
            submit("veterinarians", dict(name=name.strip(), specialty=specialty.strip()))
    st.dataframe([{"ID": v["id"], "Аты-жөні": v["name"], "Мамандануы": v["specialty"]} for v in shown_vets], width="stretch")
    delete_panel("veterinarians", shown_vets, vet_names)

with tab_visits:
    reason_search = st.text_input("Келу себебі бойынша іздеу", key="reason_search")
    shown_visits = filtered("appointments", appointments, search=reason_search.strip())
    st.subheader("Қабылдауға жазу")
    st.caption("Клиниканың жергілікті уақыты: Asia/Qyzylorda (UTC+5).")
    if pets and vets:
        with st.form("appointment"):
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
    if shown_visits:
        st.dataframe([{"ID": a["id"], "Күні мен уақыты": datetime.fromisoformat(a["starts_at"]).strftime("%d.%m.%Y %H:%M"),
                       "Жануар": pet_names.get(a["pet_id"], "Жануар табылмады"), "Ветеринар": vet_names.get(a["veterinarian_id"], "Ветеринар табылмады"),
                       "Келу себебі": a["reason"]} for a in shown_visits], width="stretch")
        delete_panel("appointments", shown_visits, {a["id"]: f"№{a['id']} · {pet_names.get(a['pet_id'], 'Жануар')} · {a['starts_at']}" for a in shown_visits})
    else:
        st.info("Бұл іздеу бойынша қабылдаулар жоқ.")
