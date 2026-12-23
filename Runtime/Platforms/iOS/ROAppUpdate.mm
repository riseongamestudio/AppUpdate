#import <Foundation/Foundation.h>

extern "C" {

// Valid until the next call.
const char *ROAppUpdateRegion() {
    static NSString *region;
    region = [NSLocale.currentLocale objectForKey:NSLocaleCountryCode];
    return region.UTF8String;
}

}
