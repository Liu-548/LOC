import sys; sys.argv=['x']
exec(open('/tmp/bake/v2.py').read().split('if __name__=="__main__":')[0])
# per pose: gravity for the hair in model space, the surface the hands touch, how much the fingers hook
CFG={"VanNguoi":((0,0,-1),0.03,1.0),"LoDau":((0,0,-1),0.03,1.0),"Tay":((0,0,-1),0.03,1.0),"LanCan":((0,0,-1),0.03,1.0),
     "NgoiXom":((0,0,-1),0.03,0.45),
     "BoTran":((0,0,1),0.03,0.45)}   # LocMa lật tư thế này 180° lên trần → trong model tóc rủ theo +Z
O=load("VanNguoi"); RINGS=sleeve_rings(O); REF=curl_fingers(O, floor=0.03)
del O
for pose,(g,floor,cs) in CFG.items():
    O=load(pose)
    if pose=="VanNguoi": curl_fingers(O, ref=None, floor=floor)   # standing builds its own (same result as REF)
    else: curl_fingers(O, ref=REF, curl_scale=cs, floor=floor)
    build_sleeve(O,"L",5,RINGS); build_sleeve(O,"R",9,RINGS)
    hv=build_hair(O, g=Vector(g), floor=(floor if g[2]<0 else None))
    for o in bpy.data.objects: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f"/tmp/bake/out/Ma_{pose}.fbx", use_selection=False, apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE", bake_space_transform=False, object_types={"MESH","EMPTY"}, add_leaf_bones=False)
    bpy.ops.wm.save_as_mainfile(filepath=f"/tmp/bake/out/Ma_{pose}.blend")
    print("XONG",pose,"toc",hv,"than",len(bpy.data.objects["Than"].data.vertices),"mong",len(bpy.data.objects["Mong"].data.vertices))
