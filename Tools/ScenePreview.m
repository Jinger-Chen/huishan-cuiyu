// Finder entry for testing one scene without modifying the signed Unity player.
#import <Foundation/Foundation.h>
#import <unistd.h>

int main(void)
{
    @autoreleasepool {
        NSBundle *launcher = NSBundle.mainBundle;
        NSString *playerName = [launcher objectForInfoDictionaryKey:@"GardenPlayerName"];
        NSString *scene = [launcher objectForInfoDictionaryKey:@"GardenPreviewScene"];
        const char *arg = [scene isEqualToString:@"cave"] ? "-garden-preview-cave" : "-garden-preview-poetry";
        NSURL *player = [[launcher.bundleURL URLByDeletingLastPathComponent]
                         URLByAppendingPathComponent:playerName isDirectory:YES];
        execl("/usr/bin/open", "open", "-n", player.fileSystemRepresentation,
              "--args", "-garden-fresh-preview", arg, (char *)NULL);
        return 1;
    }
}
