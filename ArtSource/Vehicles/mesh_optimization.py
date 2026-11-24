"""Batch static vehicle geometry by material while retaining independent wheel and door pivots."""
def merge_static_vehicle_geometry(root):
    from collections import defaultdict
    import bpy
    parents=[root]+[o for o in root.children_recursive if o.type=='EMPTY']
    before=sum(o.type=='MESH' for o in root.children_recursive)
    for parent in parents:
        groups=defaultdict(list)
        for obj in list(parent.children):
            if obj.type=='MESH' and len(obj.data.materials)==1:
                groups[obj.data.materials[0]].append(obj)
        for material,objects in groups.items():
            if len(objects)<2:continue
            bpy.ops.object.select_all(action='DESELECT')
            for obj in objects:obj.select_set(True)
            active=objects[0];name=active.name;bpy.context.view_layer.objects.active=active
            bpy.ops.object.join();active.name=name
    after=sum(o.type=='MESH' for o in root.children_recursive)
    print('STATIC MATERIAL BATCHING',before,'->',after,'meshes, wheel and door pivots retained')
