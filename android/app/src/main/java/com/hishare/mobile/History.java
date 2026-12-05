package com.hishare.mobile;

import android.content.Context;
import android.content.SharedPreferences;

import org.json.JSONArray;
import org.json.JSONObject;

import java.text.SimpleDateFormat;
import java.util.ArrayList;
import java.util.Date;
import java.util.List;
import java.util.Locale;

/** 传输记录：只存最近 200 条，用来在界面上回看「刚才那个文件存哪了」。 */
final class History {
    private static final String PREF = "hishare_history";
    private static final String KEY = "items";
    private static final int MAX = 200;

    static final class Item {
        String time = "";
        String dir = "";
        String text = "";
    }

    private History() {}

    static synchronized void add(Context context, String dir, String text) {
        if (text == null || text.trim().isEmpty()) {
            return;
        }
        try {
            SharedPreferences sp = context.getSharedPreferences(PREF, Context.MODE_PRIVATE);
            List<Item> list = parse(sp.getString(KEY, "[]"));
            Item it = new Item();
            it.time = new SimpleDateFormat("MM-dd HH:mm:ss", Locale.US).format(new Date());
            it.dir = dir;
            it.text = text;
            list.add(0, it);
            while (list.size() > MAX) {
                list.remove(list.size() - 1);
            }
            sp.edit().putString(KEY, toJson(list)).apply();
        } catch (Exception ignored) {
        }
    }

    static synchronized List<Item> recent(Context context, int limit) {
        try {
            SharedPreferences sp = context.getSharedPreferences(PREF, Context.MODE_PRIVATE);
            List<Item> list = parse(sp.getString(KEY, "[]"));
            return list.size() > limit ? list.subList(0, limit) : list;
        } catch (Exception e) {
            return new ArrayList<>();
        }
    }

    private static List<Item> parse(String raw) {
        List<Item> out = new ArrayList<>();
        try {
            JSONArray arr = new JSONArray(raw);
            for (int i = 0; i < arr.length(); i++) {
                JSONObject o = arr.optJSONObject(i);
                if (o == null) {
                    continue;
                }
                Item it = new Item();
                it.time = o.optString("t", "");
                it.dir = o.optString("d", "");
                it.text = o.optString("x", "");
                out.add(it);
            }
        } catch (Exception ignored) {
        }
        return out;
    }

    private static String toJson(List<Item> list) {
        JSONArray arr = new JSONArray();
        for (Item it : list) {
            JSONObject o = new JSONObject();
            try {
                o.put("t", it.time);
                o.put("d", it.dir);
                o.put("x", it.text);
            } catch (Exception ignored) {
            }
            arr.put(o);
        }
        return arr.toString();
    }
}
