# The kraken's arm that Captain Fathom calls down on the ring (TowerBossArm bends it in the game): laid out straight, its
# root at the origin and its tip away to the north, suckers under it. One long, no sway: the game moves it.
L, R0, n, k_ = 32.0, 1.75, 44, 9
rad = lambda s: max(.12, R0*(1-.88*s**.9))
cs = (tn1,tn2,tn3,tn1,tn2,tn4,tn4,tn2,tn1)
group('Arm')
ring = [[V(cos(a)*rad(i/n), L*i/n, sin(a)*rad(i/n)) for a in around(k_)] for i in range(n+1)]
for i in range(n):
    for j in range(k_): a, b = ring[i], ring[i+1]; face(tn4 if sin(tau*(j-.5)/k_) < -.55 else cs[(j+(i//3))%len(cs)], a[j-1], a[j], b[j], b[j-1], k='Live')
face(tn3, *ring[-1], k='Live')
y = 1.2
while y < L-.8:   # two rows of suckers underneath
    r = rad(y/L); s = r*.40
    for x in (-1,1):
        nrm = V(x*.48,0,-.88).normalized(); c = V(0,y,0)+nrm*r*.93; e = nrm.cross(N).normalized(); mk = lambda q_,h_: [c+nrm*h_+(N*cos(b)+e*sin(b))*q_ for b in around(7)]; A, B, C2, D2 = mk(s*1.05,0), mk(s,s*.30), mk(s*.55,s*.30), mk(s*.45,s*.05)
        for u,v,cc in ((A,B,sk2),(B,C2,sk1),(C2,D2,sk2)): [face(cc, u[j-1], u[j], v[j], v[j-1], k='Live') for j in range(7)]
        face(tn4, *D2, k='Live')
    y += max(.55, s*2.4)
for q in range(26):   # warts and barnacles along its back
    s = U(.03,.8); r = rad(s); a = U(.5,pi-.5); blob(V(cos(a)*r*.96, L*s, sin(a)*r*.96), V(1,1,.7)*r*U(.10,.22), pick([tn3,tn4,barn]), 8, 'Live')
