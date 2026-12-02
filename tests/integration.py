"""Run against a disposable local API and PostgreSQL database whose name contains 'test'.
Uses only the Python standard library and psql. Does not touch production databases.
EVENTIFY_TEST_API, EVENTIFY_TEST_DB, EVENTIFY_TEST_DW, PGHOST, PGPORT, PGUSER, PSQL configure the run.
"""
import base64
import concurrent.futures
import datetime as dt
import json
import os
import subprocess
import time
import urllib.error
import urllib.request
import uuid

API = os.environ.get('EVENTIFY_TEST_API', 'http://127.0.0.1:58080')
DB = os.environ.get('EVENTIFY_TEST_DB', 'eventify_test')
DW = os.environ.get('EVENTIFY_TEST_DW', 'eventify_dw_test')
assert 'test' in DB and 'test' in DW, 'Only disposable test databases are allowed'
PSQL = os.environ.get('PSQL', 'psql')

def sql(statement, database=DB):
    result = subprocess.run([PSQL, '-X', '-v', 'ON_ERROR_STOP=1', '-At', '-d', database, '-c', statement],
                            check=True, capture_output=True, text=True)
    return result.stdout.strip()

def request(method, path, token=None, body=None, expected=200):
    headers = {'Content-Type': 'application/json'}
    if token: headers['Authorization'] = 'Bearer ' + token
    req = urllib.request.Request(API + path, data=json.dumps(body).encode() if body is not None else None,
                                 method=method, headers=headers)
    try:
        with urllib.request.urlopen(req, timeout=40) as response:
            status, raw = response.status, response.read()
    except urllib.error.HTTPError as error:
        status, raw = error.code, error.read()
    assert status == expected, (method, path, status, raw.decode()[:1000])
    return json.loads(raw) if raw else None

def user(role=0):
    suffix = uuid.uuid4().hex[:10]
    email = 'test_' + suffix + '@example.com'
    body = {'username': 'test_' + suffix, 'email': email, 'password': 'Test-only-Pass123!'}
    response = request('POST', '/api/auth/register', body=body, expected=201)
    if role:
        sql(f'''UPDATE "Users" SET "Role"={role} WHERE "Email"='{email}' ''')
        response = request('POST', '/api/auth/login', body={'email': email, 'password': body['password']})
    return response['token']

def identity(token):
    part = token.split('.')[1]
    return json.loads(base64.urlsafe_b64decode(part + '=' * (-len(part) % 4)))['sub']

admin, organizer, first, second = user(1), user(2), user(), user()
spoof = request('POST','/api/auth/register',body={
    'username':'test_spoof_'+uuid.uuid4().hex[:8],
    'email':uuid.uuid4().hex+'@admin.eventify','password':'Test-only-Pass123!'},expected=201)
assert spoof['role']=='User', 'Public registration must not grant administrator privileges'
request('GET','/api/users',organizer,expected=403)
payload = {'title': 'Integration ' + uuid.uuid4().hex[:8], 'description': 'Disposable integration test event',
           'date': (dt.datetime.now(dt.timezone.utc) + dt.timedelta(days=1)).isoformat(),
           'location': 'Kyiv', 'capacity': 1, 'category': 'meetup', 'format': 'offline'}
venue = request('POST', '/api/venues', organizer, {'name':'Test venue','address':'Test address','city':'Kyiv'},201)
payload['venueId'] = venue['id']
event = request('POST', '/api/events', organizer, payload, 201)
assert event['organizerId'] == identity(organizer)
assert event['canManage'] is True
assert request('GET', f"/api/events/{event['id']}")['canManage'] is False
eid = event['id']
a = request('POST', f'/api/registrations/events/{eid}', first, expected=201)
b = request('POST', f'/api/registrations/events/{eid}', second, expected=201)
request('POST', f'/api/registrations/events/{eid}', first, expected=409)
request('GET', f"/api/registrations/{a['id']}/history", second, expected=403)
assert len(request('GET', f"/api/registrations/{a['id']}/history", first)) == 1

def approve(registration):
    try:
        request('PATCH', f"/api/registrations/{registration['id']}/status", organizer, {'status':'Approved'})
        return True
    except AssertionError as error:
        assert error.args[0][2] == 409, error
        return False

with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
    results = list(pool.map(approve, [a,b]))
assert sum(results) == 1, results
winner, loser = (a,b) if results[0] else (b,a)
winner_token = first if results[0] else second
request('POST', f"/api/registrations/{winner['id']}/attendance", organizer, expected=409)
request('PATCH', f"/api/registrations/{loser['id']}/status", organizer, {'status':'999'},400)
request('DELETE', f'/api/registrations/events/{eid}', winner_token, expected=204)
request('PATCH', f"/api/registrations/{winner['id']}/status", organizer, {'status':'Approved'},409)
again = request('POST', f'/api/registrations/events/{eid}', winner_token, expected=201)
assert again['id'] == winner['id']
request('PATCH', f"/api/registrations/{winner['id']}/status", organizer, {'status':'Approved'})
history = request('GET', f"/api/registrations/{winner['id']}/history", winner_token)
assert [x['status'] for x in history] == [0,1,3,0,1], history

# A separate admin-owned event must not be managed or reported to this organizer.
other = request('POST','/api/events',admin,payload,201)
request('PUT',f"/api/events/{other['id']}",organizer,payload,403)
request('DELETE',f"/api/events/{other['id']}",organizer,expected=403)

request('POST','/api/analytics/refresh',admin)
counts_before = sql('SELECT (SELECT count(*) FROM dw.fact_registration),(SELECT count(*) FROM dw.fact_status_change),(SELECT count(*) FROM dw.dim_event)',DW)
request('POST','/api/analytics/refresh',admin)
assert counts_before == sql('SELECT (SELECT count(*) FROM dw.fact_registration),(SELECT count(*) FROM dw.fact_status_change),(SELECT count(*) FROM dw.dim_event)',DW)
assert sql('SELECT count(*) FROM (SELECT source_event_id,date_key FROM dw.fact_event_daily_snapshot GROUP BY 1,2 HAVING count(*)>1) x',DW)=='0'
rows = request('GET','/api/analytics/events',organizer)
assert not any(x['event_id']==other['id'] for x in rows)
metrics = next(x for x in rows if x['event_id']==eid)
assert metrics['approved']==1 and metrics['registrations']==2 and metrics['occupancy_percent']==100

# Move only this test fixture to just after start. History remains before the new start instant.
sql(f'''UPDATE "Events" SET "Date"=clock_timestamp() WHERE "Id"='{eid}' ''')
time.sleep(.1)
request('POST',f"/api/registrations/{winner['id']}/attendance",organizer)
request('POST',f"/api/registrations/{winner['id']}/attendance",organizer)
request('POST',f"/api/registrations/{loser['id']}/attendance",organizer,expected=409)
request('DELETE',f'/api/registrations/events/{eid}',winner_token,expected=409)
request('POST','/api/analytics/refresh',admin)
metrics = next(x for x in request('GET','/api/analytics/events',organizer) if x['event_id']==eid)
assert metrics['attendance']==1 and metrics['attendance_percent']==100, metrics
assert sql(f"SELECT count(*) FROM dw.dim_event WHERE source_id='{eid}'",DW)=='2'
request('DELETE',f'/api/events/{eid}',organizer,expected=204)
request('GET',f'/api/events/{eid}',expected=404)
assert any(x['id']==winner['id'] for x in request('GET','/api/registrations/me',winner_token)['items'])
assert len(request('GET',f"/api/registrations/{winner['id']}/history",winner_token))==5
request('POST','/api/analytics/refresh',admin)
assert any(x['event_id']==eid for x in request('GET','/api/analytics/events',organizer))
print('PASS: ownership, history, cancellation/reactivation, concurrent capacity, attendance, archive preservation, ETL idempotence, SCD2 and metrics')
