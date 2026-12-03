using UnityEngine;
using System.Collections;
using UnityEngine.UI;
/**
  * Scene:N/A
  * Object:N/A
  * Description: Ova skripta se koristi da docara efekat kucanja teksta kao na kucacoj masini. Potrebno je skriptu nakaciti na GameObject koji ima Componentu Text novog UI sistema(od 4.6 verzija Unity-a, pa na dalje.
  * 
  **/
public class DialogPanda : MonoBehaviour {

//	string[] pandaDialogStage1 = new string[]   {"Ironpaw: This is our territory and I'm taking it back!", 
//		"Ironpaw: You can laugh now Brazut, but I will have the last laugh!", 
//		"Ironpaw: I am Commander Ironpaw! Remember my name, it is the last you will ever hear!"};
//	
//	string[] pandaDialogStage2 = new string[]   {"铁爪：你可以嘲笑我，但胜利终将属于我！", 
//		"铁爪：我才不怕你，泽伦克斯！开战吧！", 
//		"铁爪：你的话吓不到我！这场战斗我会赢！"};
//	
//	string[] pandaDialogStage3 = new string[]   {"铁爪：我不怕你，格兹贝克！该复仇了！", 
//		"铁爪：格兹贝克，你真让我恶心！你完蛋了！", 
//		"铁爪：这次你连晚饭都别想吃了！我要消灭你和你的邪恶爪牙！"};
//	
//	string[] pandaDialogStage4 = new string[]   {"铁爪：斯皮茨帕兹，今晚你能尝到的只有我的子弹！", 
//		"铁爪：放马过来吧斯皮茨帕兹！你的飞机更大，但我照样打败你！", 
//		"铁爪：我不怕，你的话毫无意义！铁爪绝不投降！"};
//
//	string[] pandaDialogStage5 = new string[]   {"铁爪：省省吧纳兹格尔！战场上见真章！", 
//		"铁爪：不，你要为伤害我朋友付出一切代价！", 
//		"铁爪：你再也不会伤到任何一只熊猫！我要拯救我的家园！"};
//
//	string pandaDialogStage6 = "铁爪：为了救出朋友，我用空手也能打倒你！";
//	string pandaDialogStage7 = "铁爪：废话少说，开打吧！我会在战场上让你见识我的实力！";
//	string pandaDialogStage8 = "铁爪：我的使命是拯救家园，我永不放弃！";
//	string pandaDialogStage9 = "铁爪：我要把朋友们从你的血腥统治中解救出来！绝不投降！";
//	string pandaDialogStage10 = "铁爪：我走到这一步可不会认输！来吧，维兹玛兹！";

	string[] pandaDialogStage1 = new string[]   {"铁爪：威胁小狐狸可不是件简单的事。", 
		"铁爪：我蜇人像蜜蜂。你感觉到了吗？", 
		"铁爪：大家都叫我哥布林终结者。让我给你演示一下。"};
	
	string[] pandaDialogStage2 = new string[]   {"铁爪：这不是你要找的那只小狐狸。", 
		"铁爪：你的脚很臭，我保证！", 
		"铁爪：你打错号码了，这里没有小狐狸。"};
	
	string[] pandaDialogStage3 = new string[]   {"铁爪：我会把你本人端上晚餐桌。", 
		"铁爪：我的天，一只会说话的哥布林！", 
		"铁爪：你知道烤哥布林是什么味道吗？"};
	
	string[] pandaDialogStage4 = new string[]   {"铁爪：你吓不到我，因为你长得太搞笑了。", 
		"铁爪：我会用数码方式把你的头从身上拿下来。", 
		"铁爪：呵呵呵，斯皮茨帕兹……你这名字……挺美的，伙计。"};
	
	string[] pandaDialogStage5 = new string[]   {"铁爪：你照过镜子吗？还是不敢买一面？", 
		"铁爪：我要毁灭你。然后再折磨你。", 
		"铁爪：你干嘛不回你来的地方去？"};
	
	string pandaDialogStage6 = "铁爪：我会尽快解决你，我还有更重要的事。";
	string pandaDialogStage7 = "铁爪：这也太离谱了。";
	string pandaDialogStage8 = "铁爪：这些名字都是什么啊？克鲁姆？真的？";
	string pandaDialogStage9 = "铁爪：在这里你没有力量。";
	string pandaDialogStage10 = "铁爪：我走到这一步可不会认输！来吧，维兹玛兹！";

	public static bool dialogPressed = false;
	public static bool pandaCanSpeak = true;
	public static bool noTutorial = true;

	float letterPause = 0.05f;
	Text PandaMessageText;
	string message;
	// Use this for initialization
	void Start () {

		switch(LevelGenerator.currentStage)
		{
		case 1:
			message = pandaDialogStage1[DialogBoss.versionDialog];
			break;
		case 2:
			message = pandaDialogStage2[DialogBoss.versionDialog];
			break;
		case 3:
			message = pandaDialogStage3[DialogBoss.versionDialog];
			break;
		case 4:
			message = pandaDialogStage4[DialogBoss.versionDialog];
			break;
		case 5:
			message = pandaDialogStage5[DialogBoss.versionDialog];
			break;
		case 6:
			message = pandaDialogStage6;
			break;
		case 7:
			message = pandaDialogStage7;
			break;
		case 8:
			message = pandaDialogStage8;
			break;
		case 9:
			message = pandaDialogStage9;
			break;
		
		default:
			message = "铁爪：废话少说，开打吧！我会在战场上让你见识我的实力！";
			break;
		}
		PandaMessageText = GameObject.Find("PandaMessageText").GetComponent<Text>();
		PandaMessageText.text = "";
	}

	/// <summary>
	/// Koorutina koja oponasa prikaz teksta kao da se kuca na kucacoj masini.
	/// </summary>
	/// <param name="msg">String koji zelite da se prikaze.</param>
	IEnumerator TypeTextPanda () 
	{
		for(int i=0; i<message.Length;i++)
		{
			if(!dialogPressed)
			{
				if(!SoundManager.Instance.dialogTextTyping.isPlaying)
					SoundManager.Instance.Play_DialogTextTyping();
				PandaMessageText.text += message[i];
				yield return new WaitForSeconds (letterPause);
			}
			else
			{
				PandaMessageText.text += message[i];
				yield return new WaitForSeconds (0.01f);
			}
		}
		yield return new WaitForSeconds(0.5f);
		GameObject.Find("PandaDialogHolder/AnimationHolder").GetComponent<Animation>().Play ("DialogDepartingPanda");
	}

//	void ChangeLetterPause()
//	{
//		letterPause = 0.035f;
//	}
	



}
