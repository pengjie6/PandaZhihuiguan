using UnityEngine;
using System.Collections;

public class NotificationManager : MonoBehaviour {


	void OnApplicationPause(bool status)
	{
		if(status) //paused
		{
			
			#if UNITY_ANDROID
			try{
				
				using (AndroidJavaClass cls_UnityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) 
				{
					using (AndroidJavaObject obj_Activity = cls_UnityPlayer.GetStatic<AndroidJavaObject>("currentActivity")) 
					{
						//obj_Activity.Call("CancelNotification",11223311);
						obj_Activity.Call("SendNotification","86400","领取每日奖励，升级你的飞机！",11223312); //ovo da se otkomentarise
//						obj_Activity.Call("SendNotification","20","领取每日奖励，升级你的飞机！",11223312); //test brojke
						//obj_Activity.Call("SendNotification","432000","Come back and smash some evil baboons!",11223313);
						obj_Activity.Call("SendNotification","432000","帮助铁爪指挥官击败邪恶的哥布林！",11223313); //ovo da se otkomentarise
						//						obj_Activity.Call("SendNotification","50","帮助铁爪指挥官击败邪恶的哥布林！",11223313); //test brojke
					}
				}
				
				if(!PlayerPrefs.HasKey("LikePanda") || !PlayerPrefs.HasKey("LikeWebelinx"))
				{
					using (AndroidJavaClass cls_UnityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) 
					{
						using (AndroidJavaObject obj_Activity = cls_UnityPlayer.GetStatic<AndroidJavaObject>("currentActivity")) 
						{
							obj_Activity.Call("SendNotification","259200","访问我们的主页，赚取额外星星",11223311);
							//							obj_Activity.Call("SendNotification","80","访问我们的主页，赚取额外星星",11223311); //test brojke
						}
					}
				}
				
				
			}
			catch{}
			#elif UNITY_IPHONE
			LocalNotification notif = new LocalNotification();
			if(!PlayerPrefs.HasKey("LikePanda") || !PlayerPrefs.HasKey("LikeWebelinx"))
			{
				notif.alertBody = "访问我们的主页，赚取额外星星";
				notif.fireDate = System.DateTime.Now.AddSeconds(259200);
				//notif.userInfo.Add("code",11223311);
				NotificationServices.ScheduleLocalNotification(notif);
			}
			notif.alertBody = "领取每日奖励，升级你的飞机！";
			notif.fireDate = System.DateTime.Now.AddSeconds(86400);
			Debug.Log("NOTIF: " + notif.alertBody);
			//notif.userInfo.Add("code",11223312);
			NotificationServices.ScheduleLocalNotification(notif);
			
			notif.alertBody = "帮助铁爪指挥官击败邪恶的哥布林！";
			notif.fireDate = System.DateTime.Now.AddSeconds(432000);
			//notif.userInfo.Add("code",11223313);
			NotificationServices.ScheduleLocalNotification(notif);
			#endif
		}
		else
		{
			#if UNITY_ANDROID
			try{
				using (AndroidJavaClass cls_UnityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) 
				{
					using (AndroidJavaObject obj_Activity = cls_UnityPlayer.GetStatic<AndroidJavaObject>("currentActivity")) 
					{
						obj_Activity.Call("CancelNotification",11223311);
						obj_Activity.Call("CancelNotification",11223312);
						obj_Activity.Call("CancelNotification",11223313);
					}
				}
			}
			catch{}
			#elif UNITY_IPHONE
			Debug.Log("treba da otkaze prvu: ");
			CancelLocalNotification("访问我们的主页，赚取额外星星");
			Debug.Log("treba da otkaze drugu: ");
			CancelLocalNotification("领取每日奖励，升级你的飞机！");
			Debug.Log("treba da otkaze trecu: ");
			CancelLocalNotification("帮助铁爪指挥官击败邪恶的哥布林！");
			#endif
		}
	}

	#if UNITY_IPHONE
	void CancelLocalNotification(string body)
	{
		Debug.Log("Notifikacija ima: " + NotificationServices.scheduledLocalNotifications.Length);
		LocalNotification[] niz = NotificationServices.scheduledLocalNotifications;
		
		foreach(LocalNotification notif in niz)
		{
			//Debug.Log("otkazivanje: " + notif.userInfo["code"].ToString());
			if(notif.alertBody == body)
				NotificationServices.CancelLocalNotification(notif);
		}
	}
	#endif

	void OnApplicationQuit()
	{
		#if UNITY_ANDROID
		try{
			
			using (AndroidJavaClass cls_UnityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) 
			{
				using (AndroidJavaObject obj_Activity = cls_UnityPlayer.GetStatic<AndroidJavaObject>("currentActivity")) 
				{
					//obj_Activity.Call("CancelNotification",11223311);
					obj_Activity.Call("SendNotification","86400","领取每日奖励，升级你的飞机！",11223312); //ovo da se otkomentarise
					//						obj_Activity.Call("SendNotification","20","领取每日奖励，升级你的飞机！",11223312); //test brojke
					//obj_Activity.Call("SendNotification","432000","Come back and smash some evil baboons!",11223313);
					obj_Activity.Call("SendNotification","432000","帮助铁爪指挥官击败邪恶的哥布林！",11223313); //ovo da se otkomentarise
					//						obj_Activity.Call("SendNotification","50","帮助铁爪指挥官击败邪恶的哥布林！",11223313); //test brojke
				}
			}
			
			if(!PlayerPrefs.HasKey("LikePanda") || !PlayerPrefs.HasKey("LikeWebelinx"))
			{
				using (AndroidJavaClass cls_UnityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) 
				{
					using (AndroidJavaObject obj_Activity = cls_UnityPlayer.GetStatic<AndroidJavaObject>("currentActivity")) 
					{
						obj_Activity.Call("SendNotification","259200","访问我们的主页，赚取额外星星",11223311);
						//							obj_Activity.Call("SendNotification","80","访问我们的主页，赚取额外星星",11223311); //test brojke
					}
				}
			}
			
			
		}
		catch{}
		#elif UNITY_IPHONE
		LocalNotification notif = new LocalNotification();
		if(!PlayerPrefs.HasKey("LikePanda") || !PlayerPrefs.HasKey("LikeWebelinx"))
		{
			notif.alertBody = "访问我们的主页，赚取额外星星";
			notif.fireDate = System.DateTime.Now.AddSeconds(259200);
			//notif.userInfo.Add("code",11223311);
			NotificationServices.ScheduleLocalNotification(notif);
		}
		notif.alertBody = "领取每日奖励，升级你的飞机！";
		notif.fireDate = System.DateTime.Now.AddSeconds(86400);
		Debug.Log("NOTIF: " + notif.alertBody);
		//notif.userInfo.Add("code",11223312);
		NotificationServices.ScheduleLocalNotification(notif);
		
		notif.alertBody = "帮助铁爪指挥官击败邪恶的哥布林！";
		notif.fireDate = System.DateTime.Now.AddSeconds(432000);
		//notif.userInfo.Add("code",11223313);
		NotificationServices.ScheduleLocalNotification(notif);
		#endif
	}
}
