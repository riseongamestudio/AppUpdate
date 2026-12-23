#import <UIKit/UIKit.h>

extern "C" {

int ROAppUpdateIsDark() {
    return UIScreen.mainScreen.traitCollection.userInterfaceStyle == UIUserInterfaceStyleDark;
}

// Valid until the next call.
const char *ROAppUpdateRegion() {
    static NSString *region;
    region = [NSLocale.currentLocale objectForKey:NSLocaleCountryCode];
    return region.UTF8String;
}

}
