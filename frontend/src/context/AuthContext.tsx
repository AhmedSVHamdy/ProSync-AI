import {createContext,useContext,useEffect,useState,ReactNode} from 'react';
import {authApi,tokenStore} from '../api/client';
import type {User,AuthTokens} from '../types/api';
type AuthValue={user:User|null;loading:boolean;login:(tokens:AuthTokens)=>Promise<void>;logout:()=>Promise<void>};
const AuthContext=createContext<AuthValue|null>(null);
let profilePromise:Promise<User>|null=null;
function getProfile(){if(!profilePromise){profilePromise=authApi.me().then(({data})=>data as User).finally(()=>{profilePromise=null;});}return profilePromise;}
export function AuthProvider({children}:{children:ReactNode}){const [user,setUser]=useState<User|null>(null);const [loading,setLoading]=useState(!!tokenStore.access);
 useEffect(()=>{let active=true;if(!tokenStore.access){setLoading(false);return()=>{active=false};}getProfile().then(profile=>{if(active)setUser(profile);}).catch(()=>{if(active){tokenStore.clear();setUser(null);}}).finally(()=>{if(active)setLoading(false);});return()=>{active=false};},[]);
 const login=async(tokens:AuthTokens)=>{tokenStore.set(tokens.accessToken,tokens.refreshToken);setLoading(true);try{setUser(await getProfile());}catch(error){tokenStore.clear();setUser(null);throw error;}finally{setLoading(false);}};
 const logout=async()=>{try{await authApi.logout();}finally{tokenStore.clear();setUser(null);}};
 return <AuthContext.Provider value={{user,loading,login,logout}}>{children}</AuthContext.Provider>;
}
export function useAuth(){const value=useContext(AuthContext);if(!value)throw new Error('useAuth must be used within AuthProvider');return value;}
