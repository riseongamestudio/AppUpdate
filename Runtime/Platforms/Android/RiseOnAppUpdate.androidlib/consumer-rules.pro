# Unity reaches these Java members and the proxy callback by name through JNI.
-keep class com.riseon.appupdate.PlayUpdate { public static *; }
-keep interface com.riseon.appupdate.PlayUpdate$Listener { *; }
