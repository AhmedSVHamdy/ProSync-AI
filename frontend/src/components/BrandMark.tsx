import {Orbit, Sparkles} from 'lucide-react';
export function BrandMark({size=20}:{size?:number}){return <span className="brand-mark brand-mark-3d" aria-hidden="true"><Orbit size={size}/><Sparkles className="brand-spark" size={Math.max(9,size*.55)}/></span>}
export function BrandName(){return <span className="brand-lockup"><span className="brand-name">ProSync <em>AI</em></span><small className="brand-tagline">AI Team Workspace</small></span>}
