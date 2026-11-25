def test_registration_permissions_and_duplicate(raw_client):
    data = {"username": "new_reader", "password": "StrongPassword123!"}
    response = raw_client.post("/api/auth/register", json=data)
    assert response.status_code == 201
    assert response.json() == {"username": "new_reader", "role": "viewer"}
    assert raw_client.post("/api/auth/register", json=data).status_code == 409
    token = raw_client.post("/api/auth/login", json=data).json()["access_token"]
    headers = {"Authorization": f"Bearer {token}"}
    assert raw_client.get("/api/owners", headers=headers).status_code == 200
    assert raw_client.post("/api/owners", headers=headers, json={"name": "Test", "phone": "123"}).status_code == 403
    assert raw_client.post("/api/auth/register", json={**data, "role": "admin"}).status_code == 422


def test_registration_rejects_weak_password(raw_client):
    assert raw_client.post("/api/auth/register", json={"username": "reader_two", "password": "short"}).status_code == 422
