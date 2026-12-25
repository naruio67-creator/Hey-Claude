# feed.py <commit> <notes>: writes updates/latest.json, which every installed copy reads. <commit> holds the app/ folder of this version
import hashlib, json, os, sys
commit, notes = sys.argv[1:]; assert len(commit) == 40, 'the full id of the commit, please'
root = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); app = os.path.join(root, 'app')
files = sorted(os.path.relpath(os.path.join(d, f), app).replace(os.sep, '/') for d, _, fs in os.walk(app) for f in fs)
feed = {'version': json.load(open(app + '/package.json'))['version'], 'engine': 45, 'commit': commit, 'notes': notes, 'files': {f: hashlib.sha256(open(app + '/' + f, 'rb').read()).hexdigest() for f in files}}
json.dump(feed, open(root + '/updates/latest.json', 'w'), indent=1); print(feed['version'], len(files), 'files')
