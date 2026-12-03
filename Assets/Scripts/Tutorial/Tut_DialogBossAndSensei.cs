using UnityEngine;
using System.Collections;
using UnityEngine.UI;
/**
  * Scene:N/A
  * Object:N/A
  * Description: Ova skripta se koristi da docara efekat kucanja teksta kao na kucacoj masini. Potrebno je skriptu nakaciti na GameObject koji ima Componentu Text novog UI sistema(od 4.6 verzija Unity-a, pa na dalje.
  * 
  **/
public class Tut_DialogBossAndSensei : MonoBehaviour {
	public static int versionDialog;
	public static int randomNumber;

	string senseiName = "竹隐先生";
	string bossName = "夜露妖";
	public string currentName = "竹隐先生";

	string[] messages = new string[] {
		"按住屏幕并拖动手指来操控飞机！",
		/*"按住屏幕任意位置继续游戏",*/
		"收集星星，为你的飞机购买升级和武器！",
		"松开手指即可释放超级武器！",
		"你没有松开手指，我可没时间陪你。现在就点击武器来使用它！",
		"点击武器即可使用！",
		"在机库里升级你的武器。",
		"小心！这是个非常强大的敌人！",
		"夜露妖：强大的夜露妖转眼就能把你捏碎！愚蠢的小团团！",
		"现在就结束这一切！"
	};
	//string[] bossName = new string[] {"","竹隐先生","竹隐先生","竹隐先生","竹隐先生","竹隐先生","竹隐先生","Trugon","Kerugm","Gixemuek","夜露妖"};
//	string[] bossDialogStage1 = new string[]   {"Brazut: How dare you come to Brazut?! Squash panda! Waaargh!", 
//		"Brazut: You wanna beat Brazut with that little toy? Tee hee har har hur ur!!!", 
//		"Brazut: Wanna fight Brazut?! Who you think you arrrrr?!"};
//	
//	string[] bossDialogStage2 = new string[]   {"Zerunx: Hoy, you funny panda! You can't beat the mighty Zerunx!", 
//		"Zerunx: This is war! Ghee'Haad! Zerunx smash you!", 
//		"Zerunx: Grrrrr!!! Boring panda! Feel the anger of Zerunx!"};
//	
//	string[] bossDialogStage3 = new string[]   {"Gezbek: G'Roat!!! Gezbek crunch pandas!!! Dinner time!", 
//		"Gezbek: Gezbek hungry! Gezbek eat panda! Nom nom nom!!!", 
//		"Gezbek: Gezbek crush your funny plane! Goblins, we eat panda for dinner!"};
//	
//	string[] bossDialogStage4 = new string[]   {"Spitspaz: Ironpaw, we finally meet! Spitspaz make panda burgers! Yum yum!", 
//		"Spitspaz: Grrrrr, you really have the guts! Too bad Spitspaz must smash your toy plane!", 
//		"Spitspaz: Spitspaz hurt panda! Prepare for pain! Waaargh!"};
//	
//	string[] bossDialogStage5 = new string[]   {"Nazgel: Ironpaw, I was waiting for you! Now you feel my rage! Aarghh!", 
//		"Nazgel: Nobody mess with Nazgel! Now you gonna pay!", 
//		"Nazgel: Nazgel destroy pandas for fun! You be next! Grrrrr!!!"};
//	
//	string bossDialogStage6 = "Mornuk: Panda beat Mornuk in that toy?! Tee hee har har hur ur!";
//	string bossDialogStage7 = "Trugon: Do you know who is I? Trugon smash you in pieces!!! Waaargh!";
//	string bossDialogStage8 = "Kerugm: Mighty Kerugm crunch you in no time! Foolish little panda!";
//	string bossDialogStage9 = "Gixemuek: RAWR!!!! This is your end! Gixemux smash panda!!!";
//	string bossDialogStage10 = "Wizmaz: You destroyed my best warriors! Now you gonna pay Ironpaw!!! GRRRRR!!!";
//	
//	public static bool dialogPressed = false;
	
	float letterPause = 0.035f;
	Text BossMessageText;
	string message;
	// Use this for initialization
	void Awake () {
		//versionDialog = 1;//Random.Range(0,3);
//		if(LevelGenerator.currentStage<11)
//		{
//			GameObject.Find("BossNameText").GetComponent<Text>().text = bossName[LevelGenerator.currentStage];
//		}
//		else
//		{
//			randomNumber = Random.Range(1,11);
//			GameObject.Find("BossNameText").GetComponent<Text>().text = bossName[randomNumber];
//		}
//		
//		switch(LevelGenerator.currentStage)
//		{
//		case 1:
//			message = bossDialogStage1[versionDialog];
//			GameObject.Find("BossFace").GetComponent<Image>().sprite = GameObject.Find("BossReference1").GetComponent<Image>().sprite;
//			break;
//		case 2:
//			message = bossDialogStage2[versionDialog];
//			GameObject.Find("BossFace").GetComponent<Image>().sprite = GameObject.Find("BossReference2").GetComponent<Image>().sprite;
//			break;
//		case 3:
//			message = bossDialogStage3[versionDialog];
//			GameObject.Find("BossFace").GetComponent<Image>().sprite = GameObject.Find("BossReference3").GetComponent<Image>().sprite;
//			break;
//		case 4:
//			message = bossDialogStage4[versionDialog];
//			GameObject.Find("BossFace").GetComponent<Image>().sprite = GameObject.Find("BossReference4").GetComponent<Image>().sprite;
//			break;
//		case 5:
//			message = bossDialogStage5[versionDialog];
//			GameObject.Find("BossFace").GetComponent<Image>().sprite = GameObject.Find("BossReference5").GetComponent<Image>().sprite;
//			break;
//		case 6:
//			message = bossDialogStage6;
//			GameObject.Find("BossFace").GetComponent<Image>().sprite = GameObject.Find("BossReference6").GetComponent<Image>().sprite;
//			break;
//		case 7:
//			message = bossDialogStage7;
//			GameObject.Find("BossFace").GetComponent<Image>().sprite = GameObject.Find("BossReference7").GetComponent<Image>().sprite;
//			break;
//		case 8:
//			message = bossDialogStage8;
//			GameObject.Find("BossFace").GetComponent<Image>().sprite = GameObject.Find("BossReference8").GetComponent<Image>().sprite;
//			break;
//		case 9:
//			message = bossDialogStage9;
//			GameObject.Find("BossFace").GetComponent<Image>().sprite = GameObject.Find("BossReference9").GetComponent<Image>().sprite;
//			break;
//		case 10:
//			message = bossDialogStage10;
//			GameObject.Find("BossFace").GetComponent<Image>().sprite = GameObject.Find("BossReference10").GetComponent<Image>().sprite;
//			break;
//		default:
//			message = bossName[randomNumber] +": Do you know who is I? "+ bossName[randomNumber] +" smash you in pieces!!! Waaargh!";
//			GameObject.Find("BossFace").GetComponent<Image>().sprite = GameObject.Find("BossReference"+randomNumber).GetComponent<Image>().sprite;
//			break;
//		}
		BossMessageText = GameObject.Find("BossMessageText").GetComponent<Text>();
		GameObject.Find("BossNameText").GetComponent<Text>().text = currentName;
		BossMessageText.text = "";
	}

	public void DetermineDialogProperties(int number)
	{
		BossMessageText.text = "";
		if(number >= 7)
		{
			currentName = bossName;
			GameObject.Find("BossFace").GetComponent<Image>().sprite = GameObject.Find("BossReference1").GetComponent<Image>().sprite;
			GameObject.Find("BossNameText").GetComponent<Text>().text = currentName;
		}
		message = messages[number];

	}

	public IEnumerator TypeTextBoss () 
	{
		if(TutorialEvents.expectingRelease == 2)
		{
			BossMessageText = GameObject.Find("BossMessageTextForce").GetComponent<Text>();
			BossMessageText.text = System.String.Empty;
			if(TutorialEvents.releasedFinger)
				message = "点击武器即可使用！";
			else
				message = "你没有松开手指，我可没时间陪你。现在就点击武器来使用它！";
			System.DateTime timeToShowNextElement;

			for(int i=0; i<message.Length;i++)
			{
				if(!SoundManager.Instance.dialogTextTyping.isPlaying)
					SoundManager.Instance.Play_DialogTextTyping();
				BossMessageText.text += message[i];
				timeToShowNextElement = System.DateTime.Now.AddSeconds(letterPause);
				while(System.DateTime.Now < timeToShowNextElement)
				{
					yield return null;
				}

				//yield return new WaitForSeconds (letterPause);
			}
			timeToShowNextElement = System.DateTime.Now.AddSeconds(2f);
			while(System.DateTime.Now < timeToShowNextElement)
			{
				yield return null;
			}
			//yield return new WaitForSeconds(1f);
			GameObject.Find("BossDialogHolderForce/AnimationHolder").GetComponent<Animator>().Play ("DialogDepartingBoss");
		}
		else
		{
			for(int i=0; i<message.Length;i++)
			{
				if(!SoundManager.Instance.dialogTextTyping.isPlaying)
					SoundManager.Instance.Play_DialogTextTyping();
				BossMessageText.text += message[i];
				yield return new WaitForSeconds (letterPause);
			}
			yield return new WaitForSeconds(1f);
			//"OVDE VEROVATNO CE DA BUDE DOVOLJNO DA SE STAVI USLOV KADA JE EXPECTINGRELEASE == 0, I DA SE PROVERI DA LI MOZE JOS NEGDE OSIM NA USE WEAPON, POSTO BI TO JEDINO TREBALO DA MOZE!!!!!"
			if(TutorialEvents.expectingRelease == 0 || TutorialEvents.expectingRelease == 3)
				GameObject.Find("BossDialogHolder/AnimationHolder").GetComponent<Animation>().Play ("DialogDepartingBoss");
		}
	}

	public IEnumerator TypeTextSenseiShop()
	{
		message = "这里就是机库，你可以用宝贵的星星来升级飞机。";
		for(int i=0; i<message.Length;i++)
		{
			if(!SoundManager.Instance.dialogTextTyping.isPlaying)
				SoundManager.Instance.Play_DialogTextTyping();
			BossMessageText.text += message[i];
			yield return new WaitForSeconds (0.035f);
		}
		yield return new WaitForSeconds(1f);
		GameObject.Find("BossDialogHolder/AnimationHolder").GetComponent<Animation>().Play ("DialogDepartingSenseiShop");
		yield return new WaitForSeconds(0.5f);
		GameObject.Find("BossHealthArmorScoreHolder/AnimationHolder").GetComponent<Animation>().Play("BossInterfaceDeparting");
		yield return new WaitForSeconds(1f);
		GameObject.Find("BossHealthArmorScoreHolder/AnimationHolder").SetActive(false);
	}
	
	
	
	
}
