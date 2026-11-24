"""Reproducible coarse terrain interpolation; no online access during game/build use."""
import functools,json,math
from pathlib import Path
class BeachElevation:
 def __init__(self,path=None):
  self.path=Path(path)if path else Path(__file__).resolve().parent/'data/south-beach-elevation.json'
  self.data=json.loads(self.path.read_text());self.spacing=self.data['samplingSpacingMetres'];self.samples={(row['x'],row['z']):row['height']for row in self.data['samples']}
  if len(self.samples)<200:raise ValueError('Incomplete elevation reference')
 @functools.lru_cache(maxsize=150000)
 def node(self,x,z):
  if (x,z)in self.samples:return max(.15,self.samples[(x,z)])
  nearest=sorted(((x-u)**2+(z-v)**2,height)for (u,v),height in self.samples.items())[:4]
  weights=[1/max(.01,distance)for distance,height in nearest]
  return max(.15,sum(weight*entry[1]for weight,entry in zip(weights,nearest))/sum(weights))
 @functools.lru_cache(maxsize=150000)
 def at(self,x,z):
  step=self.spacing;left=math.floor(x/step)*step;bottom=math.floor(z/step)*step;tx=(x-left)/step;tz=(z-bottom)/step
  a,b,c,d=[self.node(u,v)for u,v in [(left,bottom),(left+step,bottom),(left,bottom+step),(left+step,bottom+step)]]
  # One shared planar triangle at every position, so road and terrain meshes agree.
  if tx+tz<=1:return a*(1-tx-tz)+b*tx+c*tz
  return d*(tx+tz-1)+b*(1-tz)+c*(1-tx)
 def playable(self,x,z):
  # Local flood protection raises only below-water terrain to the game's .15 m minimum.
  # This adjustment is recorded separately from the unmodified reference samples.
  return max(.15,self.at(round(x,3),round(z,3)))
