package starry.installer

import android.content.Context
import android.content.SharedPreferences

object Preferences {
    fun of(context: Context): SharedPreferences = context.getSharedPreferences("settings", Context.MODE_PRIVATE)
}
