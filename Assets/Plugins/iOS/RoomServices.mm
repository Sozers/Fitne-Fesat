#import <Foundation/Foundation.h>
#import <arpa/inet.h>
#import <string.h>

// Bonjour oda kaydını yayımlar ve çözer. Oyuncu trafiği mevcut TCP dinleyicisine gider.
@interface FFRoomDirectory : NSObject <NSNetServiceBrowserDelegate, NSNetServiceDelegate>
@property(nonatomic, strong) NSNetService *advert;
@property(nonatomic, strong) NSNetServiceBrowser *browser;
@property(nonatomic, strong) NSMutableDictionary<NSString *, NSNetService *> *found;
@property(nonatomic, strong) NSMutableDictionary<NSString *, NSString *> *addresses;
@end

@implementation FFRoomDirectory
- (instancetype)init {
    if ((self = [super init])) {
        _found = [NSMutableDictionary dictionary];
        _addresses = [NSMutableDictionary dictionary];
    }
    return self;
}
- (void)stopSearch {
    self.browser.delegate = nil;
    [self.browser stop];
    self.browser = nil;
    for (NSNetService *service in self.found.allValues) {
        service.delegate = nil;
        [service stop];
    }
    [self.found removeAllObjects];
    [self.addresses removeAllObjects];
}
- (void)netServiceBrowser:(NSNetServiceBrowser *)browser didFindService:(NSNetService *)service moreComing:(BOOL)more {
    if (browser != self.browser || self.found[service.name]) return;
    self.found[service.name] = service;
    service.delegate = self;
    [service resolveWithTimeout:6.0];
}
- (void)netServiceBrowser:(NSNetServiceBrowser *)browser didRemoveService:(NSNetService *)service moreComing:(BOOL)more {
    if (browser != self.browser) return;
    NSNetService *old = self.found[service.name];
    old.delegate = nil;
    [old stop];
    [self.found removeObjectForKey:service.name];
    [self.addresses removeObjectForKey:service.name];
}
- (void)netService:(NSNetService *)sender didNotResolve:(NSDictionary *)error {
    if (self.found[sender.name] == sender) {
        sender.delegate = nil;
        [self.found removeObjectForKey:sender.name];
    }
}
- (void)netServiceDidResolveAddress:(NSNetService *)service {
    if (self.found[service.name] != service) return;
    for (NSData *data in service.addresses) {
        if (data.length < sizeof(struct sockaddr_in)) continue;
        const struct sockaddr_in *addr = (const struct sockaddr_in *)data.bytes;
        if (addr->sin_family != AF_INET) continue;
        char ip[INET_ADDRSTRLEN];
        if (!inet_ntop(AF_INET, &addr->sin_addr, ip, sizeof(ip))) continue;
        NSString *name = [[service.name componentsSeparatedByCharactersInSet:NSCharacterSet.controlCharacterSet]
                          componentsJoinedByString:@" "];
        self.addresses[service.name] = [NSString stringWithFormat:@"%s:%ld\t%@", ip, (long)service.port, name];
        break;
    }
}
@end

// Unity çağrıları ana iş parçacığından yapılır. Bonjour da aynı run loop üzerinde çalışır.
static FFRoomDirectory *FFDirectory() {
    static FFRoomDirectory *directory;
    if (!directory) directory = [[FFRoomDirectory alloc] init];
    return directory;
}
extern "C" void FFStopAdvertise() {
    [FFDirectory().advert stop];
    FFDirectory().advert = nil;
}
extern "C" void FFAdvertise(const char *type, const char *name, int port) {
    FFStopAdvertise();
    NSNetService *service = [[NSNetService alloc] initWithDomain:@"local."
        type:[NSString stringWithUTF8String:type] name:[NSString stringWithUTF8String:name] port:port];
    FFDirectory().advert = service;
    [service publish];
}
extern "C" void FFStopBrowse() { [FFDirectory() stopSearch]; }
extern "C" void FFBrowse(const char *type) {
    FFStopBrowse();
    NSNetServiceBrowser *browser = [[NSNetServiceBrowser alloc] init];
    FFDirectory().browser = browser;
    browser.delegate = FFDirectory();
    [browser searchForServicesOfType:[NSString stringWithUTF8String:type] inDomain:@"local."];
}
extern "C" char *FFRooms() {
    // IL2CPP kopyaladıktan sonra dönen arabelleği serbest bırakır.
    return strdup([FFDirectory().addresses.allValues componentsJoinedByString:@"\n"].UTF8String);
}
