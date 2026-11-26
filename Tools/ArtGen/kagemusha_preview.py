"""Embed exported art and the same Unity timing contract in a local HTML preview."""
import base64
import json
from pathlib import Path

def write_preview(root,manifest,moves):
    art=root/'Assets/_Project/Art/Characters/Enemies/Katana/Kagemusha'
    data={'manifest':manifest,'moveset':moves,'images':{a['name']:'data:image/png;base64,'+base64.b64encode((art/a['sheet']).read_bytes()).decode() for a in manifest['animations']}}
    template=(Path(__file__).parent/'templates/kagemusha/preview.html').read_text()
    dest=root/'Docs/Characters/Kagemusha_Moveset_Preview.html';dest.parent.mkdir(parents=True,exist_ok=True)
    dest.write_text(template.replace('__KAGEMUSHA_DATA__',json.dumps(data)))
