using UnityEngine;
using System.Collections;
using UnityEngine.UI;
/**
  * Scene:N/A
  * Object:N/A
  * Description: Ova skripta se koristi da docara efekat kucanja teksta kao na kucacoj masini. Potrebno je skriptu nakaciti na GameObject koji ima Componentu Text novog UI sistema(od 4.6 verzija Unity-a, pa na dalje.
  * 
  **/
public class DialogBoss : MonoBehaviour {
	public static int versionDialog;
	public static int randomNumber;
	string[] bossName = new string[] {"","青苔翁","雾岭客","石缝叟","尖刺猴","溪畔妖","木讷熊","藤缠蛟","朽木怪","竹节虫","夜露妖"};
	string[] bossDialogStage1 = new string[]   {"青苔翁：你竟敢来见青苔翁？！碾碎这只团团！哇啊啊！", 
											    "青苔翁：你就想用那个小玩具打败青苔翁？嘿嘿哈哈吼吼！！！", 
											    "青苔翁：想跟青苔翁打？！你以为你是谁啊？！"};

	string[] bossDialogStage2 = new string[]   {"雾岭客：喂，你这只滑稽的团团！你打不过强大的雾岭客！", 
												"雾岭客：这是战争！嘿哈！雾岭客要碾碎你！", 
												"雾岭客：吼吼吼！！！无聊的团团！尝尝雾岭客的怒火吧！"};

	string[] bossDialogStage3 = new string[]   {"石缝叟：嘎嗷！！！石缝叟要嚼碎团团！！！开饭啦！", 
												"石缝叟：石缝叟饿了！石缝叟要吃团团！吧唧吧唧！！！", 
												"石缝叟：石缝叟要砸烂你那架破飞机！哥布林们，晚饭就吃团团！"};

	string[] bossDialogStage4 = new string[]   {"尖刺猴：铁爪，我们终于见面了！尖刺猴要做团团汉堡！好吃好吃！", 
												"尖刺猴：吼，你胆子真不小！可惜尖刺猴必须砸烂你的玩具飞机！", 
												"尖刺猴：尖刺猴要打团团！准备受苦吧！哇啊啊！"};

	string[] bossDialogStage5 = new string[]   {"溪畔妖：铁爪，我一直在等你！现在感受我的怒火吧！啊哈！", 
		"溪畔妖：谁也别惹溪畔妖！现在你要付出代价！", 
		"溪畔妖：溪畔妖消遣时就爱消灭团团！下一个就是你！吼吼吼！！！"};

	string bossDialogStage6 = "木讷熊：团团坐着那个玩具就能打败木讷熊？！嘿嘿哈哈吼！";
	string bossDialogStage7 = "藤缠蛟：你知道我是谁吗？藤缠蛟要把你砸成碎片！！！哇啊啊！";
	string bossDialogStage8 = "朽木怪：强大的朽木怪转眼就能嚼碎你！愚蠢的小团团！";
	string bossDialogStage9 = "竹节虫：嗷呜！！！！你的末日到了！竹节虫要砸扁团团！！！";
	string bossDialogStage10 = "夜露妖：你毁了我最强的战士！现在你必须付出代价，铁爪！！！吼吼吼！！！";

//	public static bool dialogPressed = false;

	float letterPause = 0.05f;
	Text BossMessageText;
	string message;
	// Use this for initialization
	void Awake () {
		versionDialog = Random.Range(0,3);
		if(LevelGenerator.currentStage<10)
		{
			GameObject.Find("BossNameText").GetComponent<Text>().text = bossName[LevelGenerator.currentStage];
		}
		else
		{
			randomNumber = Random.Range(1,10);
			GameObject.Find("BossNameText").GetComponent<Text>().text = bossName[randomNumber];
		}

		switch(LevelGenerator.currentStage)
		{
		case 1:
			message = bossDialogStage1[versionDialog];
			GameObject.Find("BossFace").GetComponent<Image>().sprite = GameObject.Find("BossReference1").GetComponent<Image>().sprite;
			break;
		case 2:
			message = bossDialogStage2[versionDialog];
			GameObject.Find("BossFace").GetComponent<Image>().sprite = GameObject.Find("BossReference2").GetComponent<Image>().sprite;
			break;
		case 3:
			message = bossDialogStage3[versionDialog];
			GameObject.Find("BossFace").GetComponent<Image>().sprite = GameObject.Find("BossReference3").GetComponent<Image>().sprite;
			break;
		case 4:
			message = bossDialogStage4[versionDialog];
			GameObject.Find("BossFace").GetComponent<Image>().sprite = GameObject.Find("BossReference4").GetComponent<Image>().sprite;
			break;
		case 5:
			message = bossDialogStage5[versionDialog];
			GameObject.Find("BossFace").GetComponent<Image>().sprite = GameObject.Find("BossReference5").GetComponent<Image>().sprite;
			break;
		case 6:
			message = bossDialogStage6;
			GameObject.Find("BossFace").GetComponent<Image>().sprite = GameObject.Find("BossReference6").GetComponent<Image>().sprite;
			break;
		case 7:
			message = bossDialogStage7;
			GameObject.Find("BossFace").GetComponent<Image>().sprite = GameObject.Find("BossReference7").GetComponent<Image>().sprite;
			break;
		case 8:
			message = bossDialogStage8;
			GameObject.Find("BossFace").GetComponent<Image>().sprite = GameObject.Find("BossReference8").GetComponent<Image>().sprite;
			break;
		case 9:
			message = bossDialogStage9;
			GameObject.Find("BossFace").GetComponent<Image>().sprite = GameObject.Find("BossReference9").GetComponent<Image>().sprite;
			break;
		
		default:
			message = bossName[randomNumber] +"：你知道我是谁吗？"+ bossName[randomNumber] +"要把你砸成碎片！！！哇啊啊！";
			GameObject.Find("BossFace").GetComponent<Image>().sprite = GameObject.Find("BossReference"+randomNumber).GetComponent<Image>().sprite;
			break;
		}
		BossMessageText = GameObject.Find("BossMessageText").GetComponent<Text>();
		BossMessageText.text = "";
	}

	IEnumerator TypeTextBoss () 
	{
		for(int i=0; i<message.Length;i++)
		{
			if(!DialogPanda.dialogPressed)
			{
				if(!SoundManager.Instance.dialogTextTyping.isPlaying)
					SoundManager.Instance.Play_DialogTextTyping();
				BossMessageText.text += message[i];
				yield return new WaitForSeconds (letterPause);
			}
			else
			{
				BossMessageText.text += message[i];
				yield return new WaitForSeconds (0.01f);
			}
		}
		yield return new WaitForSeconds(1f);
		GameObject.Find("BossDialogHolder/AnimationHolder").GetComponent<Animation>().Play ("DialogDepartingBoss");
	}
	



}
