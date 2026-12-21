import assert from 'node:assert/strict'
import { initialQuality, rememberQuality } from '../src/quality.js'
const pref=Object.getOwnPropertyDescriptor(globalThis,'localStorage')
const load=(url='')=>initialQuality(new URLSearchParams(url))
const storage=new Map()
const set=value=>Object.defineProperty(globalThis,'localStorage',{value,configurable:true})
try{
 set({getItem:key=>storage.get(key),setItem:(key,value)=>storage.set(key,value)})
 assert.equal(load(),'full')
 assert.equal(load('place=30&quality=unknown'),'full')
 assert.equal(load('compat=1&quality=full'),'small')
 assert.equal(load('quality=small'),'small')
 assert.equal(load(),'full')
 assert.equal(storage.size,0)
 rememberQuality('balanced')
 assert.equal(load(),'balanced')
 assert.equal(load('quality=full'),'full')
 assert.equal(load('compat=1'),'small')
 assert.equal(load(),'balanced')
 rememberQuality('small')
 assert.equal(load(),'small')
 rememberQuality('full')
 rememberQuality('unknown')
 assert.equal(load(),'full')
 set({getItem(){throw Error('disabled')},setItem(){throw Error('disabled')}})
 assert.equal(load(),'full')
 rememberQuality('balanced')
 assert.equal(load('quality=balanced'),'balanced')
 console.log('Quality defaults, explicit modes, saved settings and blocked storage passed')
}finally{
 if(pref)Object.defineProperty(globalThis,'localStorage',pref)
 else delete globalThis.localStorage
}
