def build(k,job):
    import numpy as np
    fine=k.mode=='sculpt'
    k.layer('01 / 雪狐')
    white=k.mat('月白','F1E6D2','face')
    ink=k.mat('眼眶','152039','ink')
    pink=k.mat('耳朵','E4937A')
    gold=k.mat('虹膜','FEAE34')
    cloth=k.mat('围巾','007E99','cotton',pitch=.027)
    skin=k.mat('掌垫','D17950','skin',paint=True)
    k.ell('头',(0,0,1.85),(1,.77,.884),white,N=52,K=32)
    for side in [-1,1]:
        k.profile('立耳',[(2.22,.58*side,0,.391,.291),(2.5,.636*side,.0,.33,.252),(2.97,.818*side,0,.121,.11),(3.18,.899*side,0,.007,.005)],white)
        k.profile('耳蜗',[(2.49,.662*side,-.214,.189,.066),(2.62,.726*side,-.211,.136,.051),(2.947,.824*side,-.11,.014,.012)],pink)
        k.ell('眼眶',(.424*side,-.679,1.92),(.188,.079,.21),ink)
        k.ell('琥珀',(.414*side,-.743,1.91),(.125,.042,.149),gold)
        k.ell('瞳孔',(.403*side,-.783,1.93),(.065,.024,.099),ink)
        k.ell('亮点',(.403*side-.034,-.807,1.986),(.027,.022,.027),white)
        k.ell('鼻吻',(.133*side,-.697,1.592),(.269,.25,.206),white)
        k.tube('眉弧',[(side*.246,-.687,2.209,.006),(side*.395,-.69,2.27,.028),(side*.539,-.62,2.248,.009)],ink)
    k.ell('鼻尖',(0,-.935,1.68),(.127,.09,.075),ink)
    k.layer('02 / 披巾')
    panel=k.profile('披巾',[(0,0,0,.894,.65),(.39,0,0,.78,.544),(.79,0,0,.67,.49),(1.11,0,0,.604,.43)],cloth,64,10)
    k.fit_uv(panel,64,True,cloth)
    k.ring('围巾',(0,0,1.046),.764,.579,.182,cloth,.02)
    if fine:
        k.sew('针脚',[(.897*k.sin(t),-.654*k.cos(t),.071) for t in np.linspace(-1.32,1.32,64)],gold,.008,.043,.024)
    paw=k.profile('爪尖',[(.27,0,-.612,.014,.012),(.33,0,-.639,.113,.094),(.554,0,-.639,.124,.084),(.617,0,-.645,.006,.005)],skin,80,18)
    if fine:
        p,n=k.vertex_data(paw)
        diff=np.zeros(len(p));rgb=np.ones_like(p)
        k.crease(diff,rgb,p[:,2]-.382,.012,.009,k.gaussian(p[:,0],.081))
        k.attributes(paw,rgb); k.move_surface(paw,p+n*diff[:,None])
    return dict(details={'近景':((0,-1,.12),(0,-.61,.6),1.3)})
