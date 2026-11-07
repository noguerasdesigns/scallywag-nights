"""Regression: incomplete coastlines must fail rather than turn the bay into land."""
import pathlib,json,xml.etree.ElementTree as ET
from unittest.mock import patch
from miami_shoreline import build_shoreline
from osm_polygons import relation_polygons
from shapely.geometry import Point
R=pathlib.Path(__file__).resolve().parents[2];G=R/'geodata';data=json.loads((G/'brickell/runtime.json').read_text());original=ET.parse

def without_gap(path,*args,**kwargs):
 if pathlib.Path(path).name=='downtown-coast-gap.osm':return ET.ElementTree(ET.Element('osm'))
 return original(path,*args,**kwargs)
with patch('miami_shoreline.ET.parse',side_effect=without_gap):
 try:build_shoreline(G,data['crs'],data['bounds'])
 except ValueError as error:assert 'Incomplete coastline' in str(error)
 else:raise AssertionError('Missing shore must never silently fill the stage as land')
outer=[(0,0),(20,0),(20,20),(0,20),(0,0)];inner=[(5,5),(15,5),(15,15),(5,15),(5,5)];relation={'members':[{'role':role,'geometry':[{'lat':y,'lon':x} for x,y in ring]} for role,ring in [('outer',outer),('inner',inner)]]};polygon=relation_polygons(relation,lambda lat,lon:(lon,lat));assert polygon.area==300 and not polygon.covers(Point(10,10)) and polygon.covers(Point(2,2));print('PASS: missing OSM shore fails safely; multipolygon water holes remain holes.')
