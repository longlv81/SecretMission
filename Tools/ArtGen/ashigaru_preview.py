"""Standalone browser animation player; all sprite images embedded for file:// use."""
import base64
import json
from pathlib import Path


def write_preview(root, manifest):
    folder=root/'Assets/_Project/Art/Characters/Enemies/Yari/Ashigaru'
    data=dict(manifest)
    data['moveset']=json.loads((folder/'Enemy_Ashigaru_Moveset.json').read_text())
    data['images']={a['name']:'data:image/png;base64,'+base64.b64encode((folder/a['sheet']).read_bytes()).decode() for a in manifest['animations']}
    template=(Path(__file__).parent/'templates/ashigaru/preview.html').read_text()
    dst=root/'Docs/Characters/Ashigaru_Preview.html'
    dst.parent.mkdir(parents=True,exist_ok=True)
    dst.write_text(template.replace('__ASSET_DATA__',json.dumps(data)))
