#include <cmath>
#include <vector>
#include <algorithm>
using namespace std;
struct V{float x,y,z;};
const int W=2304,L=2944;
const float dx=.76f,dy=-.52f;
V proj(V p){return {320+(p.x+p.z*dx)*24,320+(p.y+p.z*dy)*24,p.z};}
extern "C" void bake(V *v,int *tri,int count,float *h,float *shade){
 vector<float> sh(L*L,-20);
 for(int j=0;j<count;j++){
 V a=proj(v[tri[j*3]]),b=proj(v[tri[j*3+1]]),c=proj(v[tri[j*3+2]]);
 float x=b.x-a.x,y=b.y-a.y,z=c.x-a.x,w=c.y-a.y,d=x*w-y*z;
 if(abs(d)<.01f)continue;
 int x0=max(0,int(min({a.x,b.x,c.x}))),x1=min(L-1,int(max({a.x,b.x,c.x})));
 int y0=max(0,int(min({a.y,b.y,c.y}))),y1=min(L-1,int(max({a.y,b.y,c.y})));
 for(int r=y0;r<=y1;r++)for(int i=x0;i<=x1;i++){
 float u=((i+.5f-a.x)*w-(r+.5f-a.y)*z)/d,t=((r+.5f-a.y)*x-(i+.5f-a.x)*y)/d;
 if(u>=0&&t>=0&&u+t<=1)sh[r*L+i]=max(sh[r*L+i],a.z+u*(b.z-a.z)+t*(c.z-a.z));}}
 for(int j=0;j<W;j++)for(int i=0;i<W;i++){
 int k=j*W+i;float z=h[k];int a=int(320+i+.5f+dx*z*24),b=int(320+j+.5f+dy*z*24);
 shade[k]=float(sh[b*L+a]>z+.115f);
 }}
