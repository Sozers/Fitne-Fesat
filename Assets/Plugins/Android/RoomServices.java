package com.fitnefesat.oyun;

import android.content.Context;
import android.net.nsd.NsdManager;
import android.net.nsd.NsdServiceInfo;
import android.os.Build;
import java.net.Inet4Address;
import java.net.InetAddress;
import java.util.LinkedHashMap;
import java.util.Map;

// Unity yalnızca ana iş parçacığından çağırır. NSD geri bildirimleri ayrı iş parçacıklarında gelebilir.
public final class RoomServices {
    private static NsdManager manager;
    private static NsdManager.RegistrationListener registration;
    private static Search current;

    private static void init(Context context) {
        if (manager == null)
            manager = (NsdManager) context.getApplicationContext().getSystemService(Context.NSD_SERVICE);
    }

    public static synchronized void advertise(Context context, String type, String name, int port) {
        init(context);
        stopAdvertise();
        NsdServiceInfo service = new NsdServiceInfo();
        service.setServiceType(type);
        service.setServiceName(name);
        service.setPort(port);
        registration = new NsdManager.RegistrationListener() {
            public void onServiceRegistered(NsdServiceInfo info) {}
            public void onServiceUnregistered(NsdServiceInfo info) {}
            public void onRegistrationFailed(NsdServiceInfo info, int code) {
                synchronized (RoomServices.class) { if (registration == this) registration = null; }
            }
            public void onUnregistrationFailed(NsdServiceInfo info, int code) {}
        };
        manager.registerService(service, NsdManager.PROTOCOL_DNS_SD, registration);
    }

    public static synchronized void stopAdvertise() {
        NsdManager.RegistrationListener old = registration;
        registration = null;
        if (old != null) {
            try { manager.unregisterService(old); } catch (IllegalArgumentException ignored) {}
        }
    }

    public static synchronized void browse(Context context, String type) {
        init(context);
        stopBrowse();
        current = new Search();
        manager.discoverServices(type, NsdManager.PROTOCOL_DNS_SD, current);
    }

    public static synchronized void stopBrowse() {
        Search old = current;
        current = null;
        if (old != null) {
            try { manager.stopServiceDiscovery(old); } catch (IllegalArgumentException ignored) {}
        }
    }

    public static synchronized String rooms() {
        return current == null ? "" : String.join("\n", current.results.values());
    }

    // Eski Android sürümleri yalnız bir çözümlemeye izin verir. Kayıpları ve eski taramaları ayıkla.
    private static final class Search implements NsdManager.DiscoveryListener {
        final Map<String, String> results = new LinkedHashMap<>();
        final Map<String, NsdServiceInfo> queue = new LinkedHashMap<>();
        NsdServiceInfo resolving;

        public void onDiscoveryStarted(String type) {}
        public void onDiscoveryStopped(String type) {}
        public void onStopDiscoveryFailed(String type, int error) {}
        public void onStartDiscoveryFailed(String type, int error) {
            synchronized (RoomServices.class) { if (current == this) stopBrowse(); }
        }
        public void onServiceFound(NsdServiceInfo service) {
            synchronized (RoomServices.class) {
                if (current != this) return;
                queue.put(service.getServiceName(), service);
                next();
            }
        }
        public void onServiceLost(NsdServiceInfo service) {
            synchronized (RoomServices.class) {
                results.remove(service.getServiceName());
                queue.remove(service.getServiceName());
            }
        }

        @SuppressWarnings("deprecation")
        private void next() {
            if (current != this || resolving != null || queue.isEmpty()) return;
            resolving = queue.values().iterator().next();
            try {
                manager.resolveService(resolving, new NsdManager.ResolveListener() {
                    public void onResolveFailed(NsdServiceInfo service, int code) { finish(null); }
                    public void onServiceResolved(NsdServiceInfo service) {
                        InetAddress host = service.getHost();
                        if (Build.VERSION.SDK_INT >= 34) {
                            for (InetAddress item : service.getHostAddresses())
                                if (item instanceof Inet4Address) { host = item; break; }
                        }
                        finish(host instanceof Inet4Address ? host.getHostAddress() + ":" + service.getPort() : null);
                    }
                });
            } catch (RuntimeException e) { finish(null); }
        }

        private void finish(String endpoint) {
            synchronized (RoomServices.class) {
                if (current != this || resolving == null) return;
                String name = resolving.getServiceName();
                if (queue.get(name) == resolving) {
                    queue.remove(name);
                    if (endpoint != null)
                        results.put(name, endpoint + "\t" + name.replace('\n', ' ').replace('\r', ' ').replace('\t', ' '));
                }
                resolving = null;
                next();
            }
        }
    }
}
