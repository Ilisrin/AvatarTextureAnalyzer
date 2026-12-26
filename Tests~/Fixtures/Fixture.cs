// Standalone test doubles for the .NET harness. Never import this file into Unity.
using System;
using System.Linq;
using System.Collections.Generic;
using RavenStudio.AvatarTextures;
namespace UnityEngine.Experimental.Rendering {
  enum GraphicsFormat { None, RGBA32 }
  static class GraphicsFormatUtility {
    public static uint ComputeMipmapSize(int w,int h,GraphicsFormat fmt) => (uint)(4L*w*h);
  }
}
namespace UnityEditor {
  static class AssetDatabase {
    public static string GetAssetPath(UnityEngine.Object t) => "Assets/"+t.name+".png";
  }
}
namespace UnityEngine {
  class Object {
    public string name;
    public static implicit operator bool(Object o)=>o!=null;
  }
  class Transform : Object { public Transform parent; }
  class GameObject:Object {
    public Transform transform;
    public bool activeInHierarchy=true;
    public Renderer[] children;
    public T[] GetComponentsInChildren<T>(bool inactive)=>children.OfType<T>().ToArray();
  }
  class Renderer:Object {
    public GameObject gameObject;
    public bool enabled=true;
    public Transform transform=>gameObject.transform;
    public Material[] sharedMaterials;
  }
  class Shader:Object {}
  class Texture:Object {}
  class Texture2D:Texture {
    public int width=4096,height=4096,mipmapCount=1;
    public bool isReadable=false,streamingMipmaps=false;
    public Experimental.Rendering.GraphicsFormat graphicsFormat=Experimental.Rendering.GraphicsFormat.RGBA32;
  }
  class Material:Object {
    public Shader shader=new Shader{name="Standard"};
    public Dictionary<string,Texture> properties=new Dictionary<string,Texture>();
    public int reads;
    public string[] GetTexturePropertyNames(){reads++;return properties.Keys.ToArray();}
    public Texture GetTexture(string p){ if(p=="_Bad") throw new InvalidOperationException();return properties[p]; }
  }
  static class Fixture {
    static int count;
    static void Verify(bool ok,string s){if(!ok)throw new Exception(s);Console.WriteLine("OK "+s);count++;}
    static void Main() {
      var root=new GameObject{transform=new Transform{name="Avatar"}};
      var hair=new GameObject{transform=new Transform{name="Hair",parent=root.transform},activeInHierarchy=false};
      var img=new Texture2D{name="White"};
      var img2=new Texture2D{name="White"};
      var unsupported=new Texture{name="Cube"};
      var normal=new Material{name="Normal",properties={{"_MainTex",img},{"_Alpha",img},{"_Cube",unsupported},{"_Empty",null}}};
      var extra=new Material{name="Other",properties={{"_MainTex",img},{"_Detail",img2},{"_Cube",unsupported}}};
      var broken=new Material{name="Broken",shader=null};
      var recover=new Material{name="Partial",properties={{"_Bad",null},{"_Good",img}}};
      root.children=new[]{new Renderer{gameObject=root,sharedMaterials=new[]{normal,null,normal}},
        new Renderer{gameObject=hair,sharedMaterials=new[]{normal,extra}},
        new Renderer{gameObject=root,enabled=false,sharedMaterials=new[]{broken,recover}}};
      var active=TextureScan.Run(root,false,out var live);
      Verify(live.Count==1 && active.RendererCount==1,"disabled and inactive exclusion");
      Verify(active.EmptySlots==1 && active.Skipped.Count==1,"one null material and one other texture");
      Verify(active.Total==67108864 && active.Rows.Values.Single().Uses.Count==4,"four references one size");
      Verify(normal.reads==1,"material cached");
      var all=TextureScan.Run(root,true,out var map);
      Verify(all.RendererCount==3 && all.Materials.Count==4,"include disabled and inactive");
      Verify(all.Rows.Count==2 && map.Count==2 && all.Total==134217728,"same names stay distinct");
      var detail=all.Rows[map.Single(pair=>pair.Value==img).Key];
      Verify(detail.Uses.Count==8 && detail.Renderers.Count==3 && detail.Materials.Count==3,"real scan fanout");
      Verify(detail.Saving(2048)==50331648 && detail.Saving(4096)==0,"cap estimate");
      Verify(detail.Uses.Any(u=>u.Hierarchy=="Avatar/Hair / Renderer" && u.Slot==1),"path and slot");
      Verify(all.Errors==2 && detail.Uses.Any(u=>u.Property=="_Good"),"continue after missing shader and property error");
      Verify(all.Skipped.Count==1,"deduplicate unsupported");
      Verify(!hair.activeInHierarchy && !root.children[2].enabled && normal.properties["_MainTex"]==img,"unchanged inputs");
      Console.WriteLine(count+" fixture checks succeeded");
    }
  }
}
