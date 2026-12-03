var go = GameObject.Find("NS_Text"); var tmp = go.GetComponent<TMPro.TextMeshPro>();
tmp.rectTransform.sizeDelta = new Vector2(110f, 22f);
tmp.enableAutoSizing = true; tmp.fontSizeMin = 10; tmp.fontSizeMax = 600; tmp.enableWordWrapping = false;
tmp.ForceMeshUpdate();
return "size="+tmp.fontSize+" bounds="+tmp.bounds.size+" pos="+go.transform.position;
