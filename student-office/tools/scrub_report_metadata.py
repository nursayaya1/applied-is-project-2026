"""Remove inherited previews and unrelated metadata without changing page content."""
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
from lxml import etree
import argparse

def scrub(path):
    path=Path(path)
    with ZipFile(path) as archive:
        parts={n:archive.read(n) for n in archive.namelist() if not n.endswith('/')}
    removed={n for n in parts if n.startswith(('customXml/','docProps/thumbnail')) or n=='docProps/custom.xml'}
    for name in removed:parts.pop(name)
    for name,data in list(parts.items()):
        if name.endswith('.rels'):
            root=etree.fromstring(data)
            for rel in list(root):
                if any(rel.get('Type','').endswith(v) for v in ('/metadata/thumbnail','/customXml','/custom-properties')):root.remove(rel)
            parts[name]=etree.tostring(root,xml_declaration=True,encoding='UTF-8',standalone=True)
    root=etree.fromstring(parts['[Content_Types].xml'])
    for node in list(root):
        if node.get('PartName','').lstrip('/') in removed:root.remove(node)
    parts['[Content_Types].xml']=etree.tostring(root,xml_declaration=True,encoding='UTF-8',standalone=True)
    root=etree.fromstring(parts['docProps/core.xml'])
    ns={'dc':'http://purl.org/dc/elements/1.1/','cp':'http://schemas.openxmlformats.org/package/2006/metadata/core-properties','dcterms':'http://purl.org/dc/terms/'}
    for key,value in {'dc:creator':'Жұматай Нұрсая','cp:lastModifiedBy':'Жұматай Нұрсая','dc:description':'','cp:category':'','dcterms:created':'2026-12-09T08:00:00Z','dcterms:modified':'2026-12-09T08:00:00Z'}.items():
        node=root.find(key,ns)
        if node is not None:node.text=value
    if path.name=='report-template.docx':
        root.find('dc:subject',ns).text='Есептің стильдері мен бет пішімі'
    parts['docProps/core.xml']=etree.tostring(root,xml_declaration=True,encoding='UTF-8',standalone=True)
    root=etree.fromstring(parts['docProps/app.xml'])
    for node in list(root):
        if etree.QName(node).localname in {'TotalTime','Words','Characters','CharactersWithSpaces','Lines','Paragraphs','Manager','Company','HeadingPairs','TitlesOfParts'}:root.remove(node)
    parts['docProps/app.xml']=etree.tostring(root,xml_declaration=True,encoding='UTF-8',standalone=True)
    tmp=path.with_suffix('.clean.docx')
    with ZipFile(tmp,'w',ZIP_DEFLATED) as archive:
        for name,data in parts.items():archive.writestr(name,data)
    tmp.replace(path)
    print(f'Metadata cleaned: {path.name}')

if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('paths',type=Path,nargs='+')
    for path in parser.parse_args().paths:scrub(path)
