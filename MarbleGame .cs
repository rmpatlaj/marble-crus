using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class MarbleGame : MonoBehaviour
{
    public float velocidad = 1.2f;
    public float velocidadDisparo = 15f;
    public int cantidadCanicas = 30;
    public int nivelesTotales = 6;
    public float intervaloCanicas = .38f;
    [Range(0f,.35f)] public float probabilidadPareja = .12f;
    [Range(3,12)] public int combosPorPoder = 5;
    [Range(0,1)] public float volumenMusica = .25f;
    [Range(0,1)] public float volumenEfectos = .8f;
    const float espacio = .48f, radio = .22f;
    readonly Color[] colores = {new Color(.98f,.22f,.3f),new Color(.18f,.55f,1),new Color(.2f,.85f,.42f),new Color(1,.79f,.15f),new Color(.72f,.31f,1),new Color(1,.47f,.12f),new Color(.15f,.95f,.93f),new Color(1,.4f,.75f)};
    Vector3[] camino;
    float[] distancias;
    GameObject rutaRaiz;
    Material materialRuta;
    readonly string[] formas = {"Media luna", "Serpiente doble", "Espiral orbital", "Corona solar", "Doble lobulo", "Fortaleza cosmica"};
    int RutaActual { get { return (nivel-1)%formas.Length; } }
    Vector3 centro = new Vector3(0,-1.5f);
    GameObject baseCanon;
    class Bola { public GameObject obj; public int color; }
    class Tiro { public GameObject obj; public Vector3 dir; public int color, rebotes; public bool especial; public int poder; }
    readonly List<Bola> bolas = new List<Bola>();
    readonly List<Tiro> tiros = new List<Tiro>();
    Sprite esfera, cuadrado, fondoSprite; SpriteRenderer fondoRenderer; readonly List<SpriteRenderer> pistas = new List<SpriteRenderer>(); Camera cam; GameObject raiz, canon, municion;
    AudioSource musica, efectos; AudioClip disparo, romper, impacto, explosion, ganar, perder, rebote;
    float avance, longitud, relojSpawn, congelado, tiempoDisparo; int nivel=1, puntosNivel, poderActual, siguientePoder; bool infinito;
    readonly string[] poderes = {"BOMBA", "RAYO", "HIELO", "ARCOIRIS", "RETROCESO", "COMETA"};
    readonly string[] mundos = {"Bosque astral", "Oceano neon", "Templo violeta", "Desierto solar", "Glaciar", "Galaxia final"};
    readonly Color[] temas = {new Color(.35f,1,.72f),new Color(.2f,.75f,1),new Color(.8f,.4f,1),new Color(1,.65f,.28f),new Color(.5f,.9f,1),new Color(1,.35f,.65f)};
    int ColoresNivel { get { return Mathf.Min(colores.Length, 4+(nivel-1)); } }
    int Meta { get { return 3000+(nivel-1)*1200; } }
    Color Tema { get { return temas[(nivel-1)%temas.Length]; } }
    AudioClip hielo, rayo, arcoiris, retroceso, cometa;
    int CargaNecesaria { get { return combosPorPoder + Mathf.Min(2,(nivel-1)/2); } }
    class Destello { public GameObject obj; public float vida; public float total; public Vector3 origen; public Vector3 direccion; public float escala; }
    readonly List<Destello> destellos = new List<Destello>(); int puntos, colorActual, exitos; bool especial, terminado, victoria;
    GUIStyle titulo, texto, boton;

    void Start()
    {
        cam = Camera.main;
        if (!cam) { var o = new GameObject("Main Camera"); o.tag="MainCamera"; cam=o.AddComponent<Camera>(); }
        if (!FindObjectOfType<AudioListener>()) cam.gameObject.AddComponent<AudioListener>();
        cam.orthographic=true; cam.transform.position=new Vector3(0,0,-10); cam.transform.rotation=Quaternion.identity;
        cam.backgroundColor=new Color(.035f,.075f,.11f);
        raiz=new GameObject("Marble Crush - escenario generado"); raiz.transform.SetParent(transform,false);
        esfera=CrearSprite(true); cuadrado=CrearSprite(false);
        CrearEscenario(); CrearAudio(); Reiniciar(true);
    }
    Sprite CrearSprite(bool circular)
    {
        const int n=96; var t=new Texture2D(n,n,TextureFormat.RGBA32,false); t.filterMode=FilterMode.Bilinear;
        for(int y=0;y<n;y++) for(int x=0;x<n;x++) {
            float u=(x-47.5f)/47.5f,v=(y-47.5f)/47.5f,r=Mathf.Sqrt(u*u+v*v);
            if(circular && r>1) t.SetPixel(x,y,Color.clear);
            else { float luz=circular? Mathf.Clamp01(.55f+.35f*Mathf.Sqrt(Mathf.Max(0,1-r*r))+.35f*Mathf.Exp(-18*((u+.35f)*(u+.35f)+(v-.35f)*(v-.35f)))):1;
                t.SetPixel(x,y,new Color(luz,luz,luz,circular?Mathf.Clamp01((1-r)*48):1)); }
        } t.Apply(); return Sprite.Create(t,new Rect(0,0,n,n),new Vector2(.5f,.5f),n);
    }
    GameObject Figura(string nombre, Sprite sprite, Color color, Vector3 pos, Vector3 escala,int orden)
    {
        var o=new GameObject(nombre); o.transform.SetParent(raiz.transform,false); o.transform.position=pos; o.transform.localScale=escala;
        var sr=o.AddComponent<SpriteRenderer>(); sr.sprite=sprite; sr.color=color; sr.sortingOrder=orden; return o;
    }
    GameObject Canica(string nombre,int color,Vector3 pos) {return Figura(nombre,esfera,color<0?ColorPoder(-color-1):colores[color],pos,Vector3.one*.44f,4);}
    void CrearEscenario()
    {
        fondoSprite=CrearFondo();
        fondoRenderer=Figura("Fondo astral",fondoSprite,Color.white,Vector3.zero,new Vector3(20,20,1),-10).GetComponent<SpriteRenderer>();
        for(int i=0;i<44;i++) {
            var rng=new System.Random(100+i); float x=(float)rng.NextDouble()*19-9.5f,y=(float)rng.NextDouble()*11-5.5f;
            Figura("Luz ambiental",esfera,new Color(.45f,.85f,1,.30f),new Vector3(x,y),Vector3.one*(.035f+(float)rng.NextDouble()*.09f),-8);
        }
        centro=new Vector3(0,-1.35f);
        baseCanon=new GameObject("Base del canon"); baseCanon.transform.SetParent(raiz.transform,false);
        Figura("Sombra canon",esfera,new Color(.015f,.025f,.05f),centro+new Vector3(0,-.08f),Vector3.one*1.65f,2).transform.SetParent(baseCanon.transform,true);
        Figura("Anillo dorado",esfera,new Color(.95f,.70f,.26f),centro,Vector3.one*1.5f,3).transform.SetParent(baseCanon.transform,true);
        Figura("Cuerpo canon",esfera,new Color(.16f,.27f,.39f),centro,Vector3.one*1.32f,4).transform.SetParent(baseCanon.transform,true);
        canon=new GameObject("Canon giratorio"); canon.transform.SetParent(raiz.transform,false); canon.transform.position=centro;
        PiezaCanon("Blindaje",new Color(.08f,.13f,.23f),.48f,0,1.42f,.64f,5);
        PiezaCanon("Metal",new Color(.61f,.76f,.83f),.5f,0,1.23f,.44f,6);
        PiezaCanon("Franja dorada",new Color(1,.72f,.24f),.80f,0,.13f,.56f,7);
        PiezaCanon("Boca",new Color(.08f,.12f,.2f),1.12f,0,.22f,.58f,7);
        PiezaCanon("Luz",new Color(.25f,1,.85f),.40f,0,.55f,.09f,8);
        Figura("Nucleo",esfera,new Color(.22f,.60f,.74f),centro,Vector3.one*.65f,9).transform.SetParent(baseCanon.transform,true);
    }
    Vector3[] ControlesRuta()
    {
        // Coordenadas de cada mapa, con espacio libre alrededor del canon.
        switch(RutaActual){
            case 0: return Puntos(-8.5f,2.7f, -6,3.6f, -1,3.7f, 5,3.5f, 7.7f,2.2f, 8,-.5f, 6.7f,-3.2f, 3.5f,-4, -2,-3.9f, -6.5f,-3.0f);
            case 1: return Puntos(-8.5f,3.4f,-5,3.5f,3.8f,3.5f,7.5f,2.7f,7.5f,1.1f,4,.45f,-4,.45f,-7.4f,-.6f,-7.5f,-2.6f,-4.8f,-3.8f,3,-3.8f,8,-3.1f);
            case 2: return Puntos(-8.5f,3.5f,-4,3.6f,4,3.6f,7.7f,2.5f,8,-1.8f,5.8f,-3.8f,-4.8f,-3.8f,-7.5f,-2.2f,-7.2f,.3f,-4.8f,1.5f,2.5f,1.5f,5.5f,.6f,5.3f,-1.6f,3,-2.0f);
            case 3: return Puntos(-8.5f,2.7f,-6.6f,3.65f,-4.6f,2.55f,-2.5f,3.65f,-.4f,2.55f,1.7f,3.65f,3.8f,2.55f,6,3.65f,8,1.9f,7.8f,-.8f,6,-3.6f,3.5f,-2.7f,1.2f,-3.8f,-1.2f,-2.7f,-3.5f,-3.8f,-6,-2.7f,-8,-3.7f);
            case 4: return Puntos(-8.5f,3.4f,-5,3.6f,-2,2.5f,2,2.5f,5,3.6f,8,2.1f,7.8f,-.4f,5.7f,-1.1f,3.3f,.15f,-3.3f,.15f,-5.7f,-1.1f,-8,-.5f,-7.7f,-3.1f,-4.8f,-4,2,-3.8f,7.7f,-3.6f);
            default: return Puntos(-8.5f,3.6f,-4,3.6f,4,3.6f,7.8f,3.0f,8,.5f,8,-2.5f,6,-3.9f,-5,-3.9f,-8,-2.8f,-8,.5f,-5.8f,1.7f,3.8f,1.7f,5.8f,.7f,5.8f,-1.5f,3.8f,-2.2f,-3.6f,-2.2f,-5.2f,-1.1f);
        }
    }
    Vector3[] Puntos(params float[] xy){var p=new Vector3[xy.Length/2];for(int i=0;i<p.Length;i++)p[i]=new Vector3(xy[2*i],xy[2*i+1]);return p;}
    void ConstruirRuta()
    {
        if(rutaRaiz){rutaRaiz.SetActive(false);Destroy(rutaRaiz);}
        pistas.Clear(); rutaRaiz=new GameObject("Ruta - "+formas[RutaActual]);rutaRaiz.transform.SetParent(raiz.transform,false);
        Vector3 nuevoCentro=RutaActual==5?new Vector3(0,-.30f):RutaActual==4?new Vector3(0,-1.8f):new Vector3(0,-1.35f);
        if(baseCanon)baseCanon.transform.position+=nuevoCentro-centro;
        centro=nuevoCentro;
        var controles=ControlesRuta();var muestras=new List<Vector3>();
        for(int i=0;i<controles.Length-1;i++){
            Vector3 a=controles[Mathf.Max(0,i-1)],b=controles[i],c=controles[i+1],d=controles[Mathf.Min(controles.Length-1,i+2)];
            int pasos=Mathf.Max(8,Mathf.CeilToInt(Vector3.Distance(b,c)*10));
            for(int j=0;j<pasos;j++){float t=j/(float)pasos,t2=t*t,t3=t2*t; muestras.Add(.5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t2+(-a+3*b-3*c+d)*t3));}
        }
        muestras.Add(controles[controles.Length-1]);camino=muestras.ToArray();distancias=new float[camino.Length];longitud=0;
        for(int i=1;i<camino.Length;i++){longitud+=Vector3.Distance(camino[i-1],camino[i]);distancias[i]=longitud;}
        if(!materialRuta){Shader shader=Shader.Find("Sprites/Default");if(!shader)shader=Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");if(shader)materialRuta=new Material(shader);}
        CapaRuta("Resplandor exterior",1.38f,Color.Lerp(Tema,Color.black,.82f),-5,Vector3.zero);
        CapaRuta("Sombra",1.12f,new Color(.015f,.025f,.055f),-4,new Vector3(0,-.08f));
        CapaRuta("Halo",1.02f,Color.Lerp(Tema,Color.black,.58f),-3,Vector3.zero);
        CapaRuta("Borde metalico",.88f,Tema,-2,Vector3.zero);
        CapaRuta("Canal",.70f,new Color(.12f,.19f,.27f),-1,Vector3.zero);
        CapaRuta("Centro",.42f,new Color(.20f,.30f,.38f),0,Vector3.zero);
        for(float x=1.2f;x<longitud-1;x+=1.5f){Vector3 p=Pos(x),v=Pos(x+.07f)-Pos(x-.07f);var marca=Figura("Marca de pista",cuadrado,new Color(.55f,.75f,.85f,.32f),p,new Vector3(.12f,.035f,1),1);marca.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg);marca.transform.SetParent(rutaRaiz.transform,true);}
        for(float d=2;d<longitud-2;d+=3.2f){Vector3 p=Pos(d),v=(Pos(d+.1f)-Pos(d-.1f)).normalized;Vector3 normal=new Vector3(-v.y,v.x);for(int lado=-1;lado<=1;lado+=2){var luz=Figura("Baliza luminosa",esfera,Tema,p+normal*.53f*lado,Vector3.one*.13f,1);luz.transform.SetParent(rutaRaiz.transform,true);}}
        Portal("Entrada",camino[0],Tema);Portal("Salida",camino[camino.Length-1],new Color(1,.32f,.22f));
    }
    void CapaRuta(string n,float ancho,Color color,int orden,Vector3 offset){
        var o=new GameObject(n);o.transform.SetParent(rutaRaiz.transform,false);var l=o.AddComponent<LineRenderer>();l.useWorldSpace=true;l.alignment=LineAlignment.View;l.textureMode=LineTextureMode.Stretch;l.numCornerVertices=4;l.numCapVertices=8;l.startWidth=l.endWidth=ancho;l.startColor=l.endColor=color;l.sortingOrder=orden;if(materialRuta)l.sharedMaterial=materialRuta;l.positionCount=camino.Length;for(int i=0;i<camino.Length;i++)l.SetPosition(i,camino[i]+offset);
    }
    void Portal(string n,Vector3 p,Color color){
        Figura(n+" halo",esfera,color,p,Vector3.one*1.10f,1).transform.SetParent(rutaRaiz.transform,true);
        Figura(n+" anillo",esfera,new Color(.12f,.18f,.25f),p,Vector3.one*.85f,2).transform.SetParent(rutaRaiz.transform,true);
        Figura(n+" centro",esfera,new Color(.015f,.025f,.05f),p,Vector3.one*.65f,3).transform.SetParent(rutaRaiz.transform,true);
    }
    void PiezaCanon(string n,Color c,float x,float y,float ancho,float alto,int orden){var o=Figura(n,cuadrado,c,centro+new Vector3(x,y),new Vector3(ancho,alto,1),orden);o.transform.SetParent(canon.transform,true);}
    Color ColorPoder(int p){switch(p){case 0:return Color.white;case 1:return new Color(1,.83f,.15f);case 2:return new Color(.38f,.95f,1);case 3:return new Color(1,.35f,.85f);case 4:return new Color(.4f,1,.35f);default:return new Color(1,.55f,.16f);}}
    Sprite CrearFondo(){
        const int w=640,h=384;var t=new Texture2D(w,h,TextureFormat.RGBA32,false);var pix=new Color[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            float u=x/(float)w,v=y/(float)h;float n=Mathf.PerlinNoise(u*5+7,v*5+2),m=Mathf.PerlinNoise(u*12,v*12+8);
            float nube=Mathf.Pow(n,3)*.65f+m*.035f;float borde=Mathf.Clamp01(1-1.2f*Vector2.Distance(new Vector2(u,v),new Vector2(.5f,.5f)));
            float ondas=Mathf.Pow(Mathf.Max(0,Mathf.Sin((v+u*.25f+n*.13f)*22)),12)*.035f;
            pix[y*w+x]=new Color(.025f+nube*.25f,.035f+nube*.46f+ondas,.07f+nube*.75f+ondas)*(.65f+.35f*borde);pix[y*w+x].a=1;
        }
        t.SetPixels(pix);t.Apply();t.filterMode=FilterMode.Bilinear;return Sprite.Create(t,new Rect(0,0,w,h),new Vector2(.5f,.5f),w);
    }
    Vector3 Pos(float d)
    {
        d=Mathf.Clamp(d,0,longitud);int i=System.Array.BinarySearch(distancias,d);if(i>=0)return camino[i];i=~i;if(i<=0)return camino[0];if(i>=camino.Length)return camino[camino.Length-1];return Vector3.Lerp(camino[i-1],camino[i],Mathf.InverseLerp(distancias[i-1],distancias[i],d));
    }
    void Reiniciar(bool partidaNueva)
    {
        foreach(var b in bolas) Destroy(b.obj); foreach(var t in tiros) Destroy(t.obj); bolas.Clear(); tiros.Clear(); if(municion)Destroy(municion);
        if(partidaNueva){nivel=1;puntos=0;}
        ConstruirRuta();
        foreach(var d in destellos)if(d.obj)Destroy(d.obj);destellos.Clear();
        avance=5; puntosNivel=0; exitos=0; siguientePoder=0; especial=false; terminado=false; victoria=false; congelado=0; relojSpawn=0; tiempoDisparo=0;
        fondoRenderer.color=Color.Lerp(Color.white,Tema,.38f); foreach(var pista in pistas)pista.color=Color.Lerp(Tema,Color.black,.35f);
        for(int i=0;i<Mathf.Clamp(cantidadCanicas,6,60);i++) AgregarCanica();
        canon.transform.position=centro; ActualizarBolas(); PrepararMunicion(); if(!musica.isPlaying)musica.Play();
    }
    void AgregarCanica(){
        // Nunca generar tres iguales seguidas. Las parejas son excepcionales.
        int n=bolas.Count, ultimo=n>0?bolas[n-1].color:-1;
        bool doble=n>1 && bolas[n-2].color==ultimo;
        bool pareja=ultimo>=0 && !doble && Random.value<probabilidadPareja/(1+.22f*(nivel-1));
        int c=ultimo;
        if(!pareja){var opciones=new List<int>();for(int j=0;j<ColoresNivel;j++)if(j!=ultimo)opciones.Add(j);c=opciones[Random.Range(0,opciones.Count)];}
        bolas.Add(new Bola{color=c,obj=Canica("Canica",c,Vector3.zero)});
    }
    void PrepararMunicion()
    {
        if(municion)Destroy(municion); var disponibles=new List<int>(); foreach(var b in bolas)if(b.obj.activeSelf&&!disponibles.Contains(b.color))disponibles.Add(b.color);
        colorActual=disponibles.Count>0?disponibles[Random.Range(0,disponibles.Count)]:Random.Range(0,ColoresNivel);
        especial=exitos>=CargaNecesaria; poderActual=siguientePoder%poderes.Length; municion=Canica("Municion",especial?-1-poderActual:colorActual,centro); municion.GetComponent<SpriteRenderer>().sortingOrder=10; if(especial)municion.transform.localScale=Vector3.one*.58f;
    }
    void ActualizarBolas(){for(int i=0;i<bolas.Count;i++){float d=avance-i*espacio; bolas[i].obj.SetActive(d>=0); bolas[i].obj.transform.position=Pos(d);}}
    void Update()
    {
        cam.orthographicSize=Mathf.Max(6.15f,10.6f/Mathf.Max(.1f,cam.aspect)); musica.volume=volumenMusica; efectos.volume=volumenEfectos;
        ActualizarDestellos();
        if(terminado)return;
        Vector3 mouse; bool click;
#if ENABLE_INPUT_SYSTEM
        if(Mouse.current==null)return;
        mouse=Mouse.current.position.ReadValue(); click=Mouse.current.leftButton.wasPressedThisFrame;
#else
        mouse=Input.mousePosition; click=Input.GetMouseButtonDown(0);
#endif
        Vector3 objetivo=cam.ScreenToWorldPoint(mouse); objetivo.z=0; Vector3 dir=(objetivo-centro).normalized;
        canon.transform.position=centro; canon.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg); municion.transform.position=centro+dir*1.23f;
        tiempoDisparo-=Time.deltaTime;
        if(click && mouse.y>Screen.height*.075f && mouse.y<Screen.height*.86f && dir.sqrMagnitude>.01f && tiempoDisparo<=0){bool esp=especial;var obj=Canica("Disparo",esp?-1-poderActual:colorActual,municion.transform.position);obj.GetComponent<SpriteRenderer>().sortingOrder=10;tiros.Add(new Tiro{obj=obj,dir=dir,color=colorActual,especial=esp,poder=poderActual}); if(esp){exitos-=CargaNecesaria;siguientePoder++;} Sonar(disparo); PrepararMunicion();tiempoDisparo=.19f;}
        congelado=Mathf.Max(0,congelado-Time.deltaTime);
        float rapidez=Mathf.Max(.1f,velocidad)*(1+Mathf.Min(nivel-1,15)*.21f)*(congelado>0?.16f:1f);
        if(bolas.Count>0)avance+=rapidez*Time.deltaTime;
        relojSpawn+=Time.deltaTime;
        if(relojSpawn>=Mathf.Max(.12f,Mathf.Min(intervaloCanicas/(1+Mathf.Min(nivel-1,15)*.14f),espacio/Mathf.Max(.1f,rapidez)))){relojSpawn=0;if(bolas.Count==0){avance=0;AgregarCanica();}else if(avance-(bolas.Count-1)*espacio>=espacio)AgregarCanica();}
        ActualizarBolas(); ActualizarTiros();
        if(!infinito && puntosNivel>=Meta)Finalizar(true); else if(avance>=longitud && bolas.Count>0)Finalizar(false);
        else if(infinito && puntosNivel>=Meta){nivel++;Reiniciar(false);Sonar(ganar);}
    }
    void ActualizarTiros()
    {
        // Subpasos para detectar impactos incluso a alta velocidad.
        int pasos=Mathf.Clamp(Mathf.CeilToInt(velocidadDisparo*Time.deltaTime/.12f),1,100); float dt=Time.deltaTime/pasos;
        for(int i=tiros.Count-1;i>=0;i--){var t=tiros[i]; bool borrar=false;
            for(int s=0;s<pasos && !borrar;s++){
                Vector3 p=t.obj.transform.position+t.dir*velocidadDisparo*dt;
                bool choca=false;
                if(Mathf.Abs(p.x)>9.4f){p.x=Mathf.Sign(p.x)*9.4f;t.dir.x=-t.dir.x;choca=true;}
                if(Mathf.Abs(p.y)>4.85f){p.y=Mathf.Sign(p.y)*4.85f;t.dir.y=-t.dir.y;choca=true;}
                if(choca){t.rebotes++;Sonar(rebote);if(t.rebotes>2){borrar=true;break;}}
                t.obj.transform.position=p;
                int hit=-1;float mejor=.44f;
                for(int j=0;j<bolas.Count;j++){if(!bolas[j].obj.activeSelf)continue;float d=Vector3.Distance(p,bolas[j].obj.transform.position);if(d<mejor){mejor=d;hit=j;}}
                if(hit>=0){Sonar(impacto);if(t.especial){AplicarPoder(t,hit);}else{int idx=hit;Vector3 tangente=Pos(avance-hit*espacio+.1f)-Pos(avance-hit*espacio-.1f);if(Vector3.Dot(p-bolas[hit].obj.transform.position,tangente)<0)idx++;bolas.Insert(idx,new Bola{color=t.color,obj=Canica("Canica",t.color,p)});avance+=espacio;Revisar(idx);}ActualizarBolas();borrar=true;}
            }
            if(borrar){Destroy(t.obj);tiros.RemoveAt(i);}
        }
    }
    void Revisar(int i)
    {
        if(i<0||i>=bolas.Count)return; int a=i,b=i,c=bolas[i].color;
        while(a>0&&bolas[a-1].color==c)a--;while(b+1<bolas.Count&&bolas[b+1].color==c)b++;
        if(b-a+1>=3){exitos++;Eliminar(a,b,romper); if(a>0&&a<bolas.Count&&bolas[a-1].color==bolas[a].color)Revisar(a);}
        if(exitos>=CargaNecesaria&&!especial&&bolas.Count>0)PrepararMunicion();
    }
    void Eliminar(int a,int b,AudioClip clip){int n=b-a+1;for(int i=b;i>=a;i--){if(bolas[i].obj.activeSelf)Estallar(bolas[i].obj.transform.position,colores[bolas[i].color]);Destroy(bolas[i].obj);bolas.RemoveAt(i);}puntos+=n*100;puntosNivel+=n*100;avance=bolas.Count==0?0:Mathf.Max(0,avance-n*espacio);Sonar(clip);}
    void AplicarPoder(Tiro t,int hit){
        Estallar(bolas[hit].obj.transform.position,ColorPoder(t.poder),20);
        switch(t.poder){
            case 0: Eliminar(Mathf.Max(0,hit-2),Mathf.Min(bolas.Count-1,hit+2),explosion); break;
            case 1: {int c=bolas[hit].color;var objetivos=new List<int>();for(int i=0;i<bolas.Count;i++)if(bolas[i].color==c&&bolas[i].obj.activeSelf)objetivos.Add(i);objetivos.Sort((a,b)=>Mathf.Abs(a-hit).CompareTo(Mathf.Abs(b-hit)));if(objetivos.Count>6)objetivos.RemoveRange(6,objetivos.Count-6);objetivos.Sort();for(int i=objetivos.Count-1;i>=0;i--)Eliminar(objetivos[i],objetivos[i],null);Sonar(rayo);break;}
            case 2: congelado=6; Eliminar(Mathf.Max(0,hit-1),Mathf.Min(bolas.Count-1,hit+1),hielo);break;
            case 3: {int c=bolas[hit].color;int a=Mathf.Max(0,hit-2),b=Mathf.Min(bolas.Count-1,hit+2);for(int i=a;i<=b;i++){bolas[i].color=c;bolas[i].obj.GetComponent<SpriteRenderer>().color=colores[c];}Sonar(arcoiris);Revisar(hit);break;}
            case 4: avance=Mathf.Max(0,avance-3.2f);Sonar(retroceso);break;
            default: {int fin=Mathf.Min(bolas.Count-1,hit+8);if((fin-hit)%2!=0)fin--;for(int j=fin;j>=hit;j-=2)Eliminar(j,j,null);Sonar(cometa);break;}
        }
    }
    void Estallar(Vector3 p,Color c,int cantidad=6){
        for(int i=0;i<cantidad;i++){float a=Random.value*Mathf.PI*2;float vida=Random.Range(.22f,.48f);float escala=Random.Range(.07f,.15f);var o=Figura("Particula",esfera,c,p,Vector3.one*escala,12);destellos.Add(new Destello{obj=o,vida=vida,total=vida,origen=p,direccion=new Vector3(Mathf.Cos(a),Mathf.Sin(a))*Random.Range(.4f,1.5f),escala=escala});}
    }
    void ActualizarDestellos(){for(int i=destellos.Count-1;i>=0;i--){var d=destellos[i];d.vida-=Time.deltaTime;if(d.vida<=0){Destroy(d.obj);destellos.RemoveAt(i);continue;}float t=1-d.vida/d.total;d.obj.transform.position=d.origen+d.direccion*t;d.obj.transform.localScale=Vector3.one*d.escala*(1-t);var sr=d.obj.GetComponent<SpriteRenderer>();Color c=sr.color;c.a=1-t;sr.color=c;}}
    void Finalizar(bool gano){terminado=true;victoria=gano;musica.Stop();Sonar(gano?ganar:perder);}
    void Sonar(AudioClip clip){if(efectos&&clip)efectos.PlayOneShot(clip);}
    AudioClip Sintetizar(string nombre,float dur,float f0,float f1,int tipo)
    {
        const int hz=44100;int n=(int)(hz*dur);float[] data=new float[n];float fase=0;var rng=new System.Random(73+tipo);
        for(int i=0;i<n;i++){float t=i/(float)hz,u=t/dur;fase+=2*Mathf.PI*Mathf.Lerp(f0,f1,u)/hz;float env=Mathf.Min(1,t/.008f)*Mathf.Pow(1-u,2);float ruido=(float)(rng.NextDouble()*2-1);float onda=Mathf.Sin(fase);if(tipo==1)onda=.55f*onda+.45f*ruido; if(tipo==2)onda=.25f*onda+.75f*ruido;data[i]=onda*env*.55f;}
        var clip=AudioClip.Create(nombre,n,1,hz,false);clip.SetData(data,0);return clip;
    }
    AudioClip Melodia(string nombre,float[] notas,float pulso,bool bucle)
    {
        const int hz=44100;int n=(int)(hz*pulso*notas.Length);float[] data=new float[n];
        for(int i=0;i<n;i++){float t=i/(float)hz;int k=Mathf.Min(notas.Length-1,(int)(t/pulso));float local=t-k*pulso;float env=Mathf.Min(1,local/.015f)*Mathf.Clamp01((pulso-local)/.06f)*Mathf.Exp(-2*local/pulso);float f=notas[k];float wave=Mathf.Sin(2*Mathf.PI*f*local)+.22f*Mathf.Sin(4*Mathf.PI*f*local); if(bucle)wave+=.35f*Mathf.Sin(2*Mathf.PI*f*.5f*local);data[i]=wave*env*.25f;}
        var clip=AudioClip.Create(nombre,n,1,hz,false);clip.SetData(data,0);return clip;
    }
    void CrearAudio()
    {
        // Fuentes independientes: la musica nunca dispara los efectos.
        var m=new GameObject("Musica automatica");m.transform.SetParent(raiz.transform,false);musica=m.AddComponent<AudioSource>();musica.playOnAwake=false;musica.loop=true;musica.spatialBlend=0;musica.volume=volumenMusica;
        var e=new GameObject("Efectos automaticos");e.transform.SetParent(raiz.transform,false);efectos=e.AddComponent<AudioSource>();efectos.playOnAwake=false;efectos.loop=false;efectos.spatialBlend=0;efectos.volume=volumenEfectos;
        musica.clip=Melodia("Musica original sintetizada",new float[]{261.63f,329.63f,392,523.25f,293.66f,349.23f,440,587.33f,220,261.63f,329.63f,440,196,246.94f,293.66f,392},.32f,true);
        disparo=Sintetizar("Disparo",.12f,850,240,0);impacto=Sintetizar("Impacto",.075f,190,90,0);romper=Sintetizar("Romper",.28f,1250,380,1);explosion=Sintetizar("Explosion",.55f,130,45,2);rebote=Sintetizar("Rebote",.1f,480,280,0);
        hielo=Sintetizar("Hielo",.55f,1600,700,0);rayo=Sintetizar("Rayo",.35f,2400,150,1);arcoiris=Melodia("Arcoiris",new float[]{440,554,659,880},.10f,false);
        retroceso=Sintetizar("Retroceso",.45f,250,900,0);cometa=Sintetizar("Cometa",.5f,1800,80,2);
        ganar=Melodia("Victoria",new float[]{523.25f,659.25f,783.99f,1046.5f},.22f,false);perder=Melodia("Derrota",new float[]{392,329.63f,261.63f,130.81f},.27f,false);
    }
    void OnDestroy(){if(materialRuta)Destroy(materialRuta);}
    void OnGUI()
    {
        if(titulo==null){titulo=new GUIStyle(GUI.skin.label){fontSize=25,fontStyle=FontStyle.Bold};titulo.normal.textColor=Color.white;texto=new GUIStyle(GUI.skin.label){fontSize=17};texto.normal.textColor=Color.white;boton=new GUIStyle(GUI.skin.button){fontSize=20};}
        float escala=Mathf.Min(Screen.width/1000f,Screen.height/600f); var anterior=GUI.matrix; GUI.matrix=Matrix4x4.Scale(new Vector3(escala,escala,1));float w=Screen.width/escala,h=Screen.height/escala;
        GUI.Box(new Rect(8,5,w-16,76),"");
        GUI.Label(new Rect(20,9,430,35),"MARBLE CRUSH  •  DELUXE",titulo);
        GUI.Label(new Rect(20,43,560,28),"Nivel "+nivel+"  |  "+formas[RutaActual]+"  |  Puntos: "+puntos,texto);
        GUI.Label(new Rect(w-345,10,335,28),especial?"PODER LISTO: "+poderes[poderActual]:"Poder: "+exitos+" / "+CargaNecesaria+"  •  "+poderes[siguientePoder%poderes.Length],texto);
        GUI.Label(new Rect(w-345,39,335,26),"Meta: "+puntosNivel+" / "+Meta+"  |  Colores: "+ColoresNivel,texto);
        GUI.color=new Color(.3f,.9f,.75f);GUI.DrawTexture(new Rect(20,76,(w-40)*Mathf.Clamp01(puntosNivel/(float)Meta),4),Texture2D.whiteTexture);GUI.color=Color.white;
        GUI.Box(new Rect(8,h-42,w-16,38),"");GUI.Label(new Rect(18,h-36,w-36,30),"Clic: disparar  •  2 rebotes  •  "+(infinito?"Modo infinito":"Campaña")+(congelado>0?"  •  HIELO: "+congelado.ToString("0.0")+" s":""),texto);
        if(terminado){float x=w/2-190,y=h/2-145;GUI.Box(new Rect(x,y,380,290),"");
            GUI.Label(new Rect(x+24,y+20,340,38),victoria?(nivel>=Mathf.Max(1,nivelesTotales)?"¡CAMPAÑA COMPLETADA!":"¡NIVEL SUPERADO!"):"¡DERROTA!",titulo);
            GUI.Label(new Rect(x+24,y+66,340,30),"Puntuación: "+puntos,texto);
            if(victoria && nivel<Mathf.Max(1,nivelesTotales)){if(GUI.Button(new Rect(x+30,y+105,320,42),"Siguiente nivel",boton)){nivel++;Reiniciar(false);}}
            else if(victoria){if(GUI.Button(new Rect(x+30,y+105,320,42),"Continuar infinito",boton)){infinito=true;nivel++;Reiniciar(false);}}
            else {if(GUI.Button(new Rect(x+30,y+105,320,42),"Nueva partida",boton)){infinito=false;Reiniciar(true);}}
            if(GUI.Button(new Rect(x+30,y+157,320,42),"Modo infinito desde nivel 1",boton)){infinito=true;Reiniciar(true);}
            if(GUI.Button(new Rect(x+30,y+209,320,42),"Reiniciar campaña",boton)){infinito=false;Reiniciar(true);}
        }
        GUI.matrix=anterior;
    }
}
